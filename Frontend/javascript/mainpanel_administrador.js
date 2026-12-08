/* ═══════════════════════════════════════════════════════
   mainpanel_administrador.js — Panel Administrador (snake_case)
   Conectado a la API real de Rever
   ═══════════════════════════════════════════════════════ */

'use strict';

const API_BASE = globalThis.API_BASE || (globalThis.location.port === '5500' ? 'https://localhost:7015/api' : '/api');

/* ──────────────────────────────────────────────────────
   1. ESTADO GLOBAL Y DATOS
   ────────────────────────────────────────────────────── */
const estado = {
  vista_admin_actual: 'tablero',
  filtro_inmuebles: 'todos',
  busqueda_inmuebles: '',
  inmueble_detalle_id: null,
  formulario_foto_abierto: false,
  filtro_usuarios: 'todos',
  busqueda_usuarios: '',
  menu_usuario_admin_abierto: false,
  cargando: false,
  error_carga: null,
  usuario_actual: null,
};

const datos = {
  inmuebles: [],
  usuarios: [],
  estados_publicacion: [],
  roles: [],
};

const ESTADOS_FALLBACK = [
  { idEstado: 1, nombre: 'pendiente' },
  { idEstado: 2, nombre: 'aprobado' },
  { idEstado: 3, nombre: 'rechazado' },
];

const ROLES_FALLBACK = [
  { idRol: 1, nombre: 'Administrador' },
  { idRol: 2, nombre: 'Vendedor' },
  { idRol: 3, nombre: 'Comprador' },
];

const config_estado_inmueble = {
  aprobado: { texto: 'Aprobado', clase: 'pildora_estado--verificada', color_punto: '#166534' },
  pendiente: { texto: 'Pendiente', clase: 'pildora_estado--pendiente', color_punto: '#C9A84C' },
  rechazado: { texto: 'Rechazado', clase: 'pildora_estado--rechazada', color_punto: '#991B1B' },
};

/* ──────────────────────────────────────────────────────
   2. UTILIDADES DE SEGURIDAD, FORMATO Y NOTIFICACIONES
   ────────────────────────────────────────────────────── */
function imagen_placeholder(texto, color = '#6B7280') {
  const texto_seguro = escapar_html(texto || 'Sin imagen');
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="640" height="420"><rect width="100%" height="100%" fill="${color}"/><text x="50%" y="50%" fill="#fff" font-family="Arial,sans-serif" font-size="24" text-anchor="middle" dominant-baseline="middle">${texto_seguro}</text></svg>`;
  return 'data:image/svg+xml;charset=UTF-8,' + encodeURIComponent(svg);
}

function escapar_html(valor) {
  return String(valor ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function normalizar_texto(texto) {
  return String(texto || '')
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .trim();
}

function obtener_iniciales(nombre) {
  const partes = String(nombre || 'US').trim().split(/\s+/).filter(Boolean);
  if (partes.length === 0) return 'US';
  return partes.map((p) => p[0]).join('').slice(0, 2).toUpperCase();
}

function formatear_precio_cop(valor) {
  const numero = Number(valor);
  if (Number.isNaN(numero)) return '$0';
  return `$${numero.toLocaleString('es-CO')}`;
}

function formatear_fecha(valor) {
  if (!valor) return '--';
  const fecha = new Date(valor);
  if (Number.isNaN(fecha.getTime())) return '--';
  return fecha.toLocaleDateString('es-CO', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });
}

function mostrar_notificacion(mensaje, tipo = 'info') {
  const contenedor = document.getElementById('contenedor_notificaciones');
  if (!contenedor) return;

  const colores = {
    exito: 'background:#10B981;color:#fff;',
    error: 'background:#EF4444;color:#fff;',
    info: 'background:#3B82F6;color:#fff;',
  };

  const notif = document.createElement('div');
  notif.setAttribute('role', 'alert');
  notif.className = 'toast_admin';
  notif.style.cssText =
    'padding:0.75rem 1.25rem;border-radius:0.5rem;font-size:0.875rem;font-weight:600;' +
    'box-shadow:0 4px 12px rgba(0,0,0,0.15);max-width:22rem;' +
    (colores[tipo] || colores.info);
  notif.textContent = mensaje;

  contenedor.appendChild(notif);
  globalThis.setTimeout(() => {
    notif.remove();
  }, 3500);
}

/* ──────────────────────────────────────────────────────
   3. AUTENTICACIÓN JWT Y CLIENTE HTTP
   ────────────────────────────────────────────────────── */
function decodificar_jwt(token) {
  try {
    const base64Url = token.split('.')[1];
    if (!base64Url) return null;
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    return JSON.parse(jsonPayload);
  } catch {
    return null;
  }
}

function obtener_usuario_desde_token() {
  const token = localStorage.getItem('token');
  if (!token) return null;

  const payload = decodificar_jwt(token);
  if (!payload) return null;

  if (payload.exp && Date.now() >= payload.exp * 1000) {
    return null;
  }

  const idRolRaw = payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ?? payload.role;
  const idUsuarioRaw = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ?? payload.nameid ?? payload.sub;
  const correo = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ?? payload.unique_name ?? payload.email ?? '';

  return {
    idUsuario: Number.parseInt(idUsuarioRaw, 10),
    correo: String(correo || ''),
    idRol: Number.parseInt(idRolRaw, 10),
    nombre: String(payload.nombre || 'Administrador'),
  };
}

function limpiar_sesion_y_redirigir(destino = '../html/login.html') {
  localStorage.removeItem('sesion_activa');
  localStorage.removeItem('token');
  localStorage.removeItem('usuario_actual');
  globalThis.location.href = destino;
}

function verificar_acceso_admin() {
  const usuario = obtener_usuario_desde_token();
  if (!usuario || Number.isNaN(usuario.idUsuario)) {
    limpiar_sesion_y_redirigir('../html/login.html');
    return null;
  }

  if (usuario.idRol !== 1) {
    globalThis.location.href = '../html/index.html';
    return null;
  }

  estado.usuario_actual = usuario;

  const el_nombre = document.getElementById('admin_nombre_usuario');
  const el_correo = document.getElementById('admin_correo_usuario');
  if (el_nombre) el_nombre.textContent = usuario.nombre || 'Administrador';
  if (el_correo) el_correo.textContent = usuario.correo || '';

  return usuario;
}

async function leer_error_respuesta(respuesta, fallback) {
  const texto = await respuesta.text();
  if (!texto) return fallback;

  try {
    const json = JSON.parse(texto);
    if (json.errors) {
      const primero = Object.values(json.errors).flat()[0];
      if (primero) return String(primero);
    }
    return json.message || json.title || texto;
  } catch {
    return texto;
  }
}

async function fetch_api(ruta, opciones = {}) {
  const token = localStorage.getItem('token');
  if (!token) {
    limpiar_sesion_y_redirigir('../html/login.html');
    throw new Error('Sesión no encontrada');
  }

  const headers = {
    Authorization: `Bearer ${token}`,
    ...(opciones.body ? { 'Content-Type': 'application/json' } : {}),
    ...(opciones.headers || {}),
  };

  const respuesta = await fetch(`${API_BASE}${ruta}`, {
    ...opciones,
    headers,
  });

  if (respuesta.status === 401) {
    limpiar_sesion_y_redirigir('../html/login.html');
    throw new Error('Tu sesión ha expirado. Inicia sesión nuevamente.');
  }

  if (!respuesta.ok) {
    const mensaje = await leer_error_respuesta(respuesta, `Error ${respuesta.status}`);
    throw new Error(mensaje);
  }

  const contenido = await respuesta.text();
  if (!contenido) return null;

  try {
    return JSON.parse(contenido);
  } catch {
    return contenido;
  }
}

/* ──────────────────────────────────────────────────────
   4. NORMALIZACIÓN DE CATÁLOGOS Y DATOS
   ────────────────────────────────────────────────────── */
function normalizar_categoria_estado(nombre_estado) {
  const norm = normalizar_texto(nombre_estado);
  if (norm.includes('aprob') || norm.includes('verif') || norm.includes('public')) return 'aprobado';
  if (norm.includes('rechaz')) return 'rechazado';
  return 'pendiente';
}

function obtener_id_estado_por_categoria(categoria) {
  const encontrado = datos.estados_publicacion.find(
    (e) => normalizar_categoria_estado(e.nombre) === categoria
  );
  if (encontrado) return encontrado.idEstado;

  const fallback = { pendiente: 1, aprobado: 2, rechazado: 3 };
  return fallback[categoria] || 1;
}

function obtener_nombre_rol(idRol) {
  const encontrado = datos.roles.find((r) => Number(r.idRol) === Number(idRol));
  if (encontrado && encontrado.nombre) {
    return encontrado.nombre.charAt(0).toUpperCase() + encontrado.nombre.slice(1);
  }
  const nombres = { 1: 'Administrador', 2: 'Vendedor', 3: 'Comprador' };
  return nombres[Number(idRol)] || `Rol ${idRol}`;
}

function mapear_inmueble_admin(item) {
  const categoria_estado = normalizar_categoria_estado(item.estado);
  const imagenes = Array.isArray(item.imagenes)
    ? item.imagenes.map((img) => ({
        idImagen: img.idImagen,
        url: img.url,
        portada: Boolean(img.portada),
      }))
    : [];

  const foto_principal = item.imagenUrl || imagenes[0]?.url || imagen_placeholder(item.titulo || 'Inmueble');
  const modo_norm = normalizar_texto(item.modo);

  return {
    id: item.idInmueble,
    nombre: item.titulo || `Inmueble #${item.idInmueble}`,
    descripcion: item.descripcion || 'Sin descripción registrada.',
    precio: Number(item.precio || 0),
    precio_formateado: formatear_precio_cop(item.precio || 0),
    es_arriendo: modo_norm.includes('arriendo'),
    modo: item.modo ? item.modo.charAt(0).toUpperCase() + item.modo.slice(1) : '--',
    ciudad: item.ciudad || 'Sin ciudad',
    localidad: item.localidad || 'Sin localidad',
    direccion: item.direccion || 'Sin dirección',
    tipo: item.tipo || 'Inmueble',
    area: item.metrosCuadrados ?? 0,
    habitaciones: item.habitaciones ?? 0,
    banos: item.banos ?? 0,
    pisos: item.pisos ?? 0,
    estrato: item.estrato ?? 0,
    idEstado: item.idEstado,
    estado_nombre: item.estado || categoria_estado,
    estado: categoria_estado,
    fecha: formatear_fecha(item.fechaPublicacion),
    idUsuario: item.idUsuario,
    propietario: item.propietario || `Usuario #${item.idUsuario}`,
    correo_prop: item.correoPropietario || '--',
    telefono_prop: item.telefonoPropietario || '--',
    foto_prop: item.fotoPerfilPropietario || null,
    observacion_rechazo: item.observacionRechazo || null,
    documentos_subidos: item.documentosSubidos ?? 0,
    documentos_aprobados: item.documentosAprobados ?? 0,
    documentos_pendientes: item.documentosPendientes ?? 0,
    foto: foto_principal,
    imagenes,
    amenidades: Array.isArray(item.caracteristicas) ? item.caracteristicas : [],
  };
}

function mapear_usuario(u) {
  return {
    id: u.idUsuario,
    nombre: u.nombre || 'Sin nombre',
    iniciales: obtener_iniciales(u.nombre),
    correo: u.correo || '--',
    telefono: u.telefono || '--',
    idRol: Number(u.idRol),
    rol_nombre: obtener_nombre_rol(u.idRol),
    confirmado: Boolean(u.confirmado),
    fecha_registro: formatear_fecha(u.fechaRegistro),
  };
}

async function cargar_datos_panel() {
  estado.cargando = true;
  estado.error_carga = null;
  renderizar_vista_actual();

  try {
    const [inmueblesResp, estadosResp, usuariosResp, rolesResp] = await Promise.all([
      fetch_api('/Inmueble/admin'),
      fetch_api('/EstadoPublicacion').catch(() => ESTADOS_FALLBACK),
      fetch_api('/Usuario'),
      fetch_api('/Rol').catch(() => ROLES_FALLBACK),
    ]);

    datos.estados_publicacion = Array.isArray(estadosResp) && estadosResp.length > 0 ? estadosResp : ESTADOS_FALLBACK;
    datos.roles = Array.isArray(rolesResp) && rolesResp.length > 0 ? rolesResp : ROLES_FALLBACK;
    datos.inmuebles = Array.isArray(inmueblesResp) ? inmueblesResp.map(mapear_inmueble_admin) : [];
    datos.usuarios = Array.isArray(usuariosResp) ? usuariosResp.map(mapear_usuario) : [];
  } catch (error) {
    console.error('Error al cargar datos del panel:', error);
    estado.error_carga = error.message || 'No se pudieron cargar los datos del servidor.';
    mostrar_notificacion(estado.error_carga, 'error');
  } finally {
    estado.cargando = false;
    renderizar_vista_actual();
  }
}

async function recargar_inmuebles() {
  const inmueblesResp = await fetch_api('/Inmueble/admin');
  datos.inmuebles = Array.isArray(inmueblesResp) ? inmueblesResp.map(mapear_inmueble_admin) : [];
}

/* ──────────────────────────────────────────────────────
   5. CAMBIO DE VISTA ADMIN
   ────────────────────────────────────────────────────── */
function cambiar_vista_admin(nombre_vista) {
  if (!nombre_vista) return;
  estado.vista_admin_actual = nombre_vista;

  document.querySelectorAll('.vista_admin').forEach((vista) => {
    vista.classList.toggle('vista_admin--activa', vista.id === `vista_${nombre_vista}`);
  });

  document.querySelectorAll('.barra_lateral__item').forEach((item) => {
    const activo = item.dataset.vista === nombre_vista;
    item.classList.toggle('barra_lateral__item--activo', activo);
    if (activo) item.setAttribute('aria-current', 'page');
    else item.removeAttribute('aria-current');
  });

  document.querySelectorAll('.nav_inferior_movil__item').forEach((item) => {
    item.classList.toggle('nav_inferior_movil__item--activo', item.dataset.vista === nombre_vista);
  });

  actualizar_encabezado_admin(nombre_vista);
  renderizar_vista_actual();
}

function renderizar_vista_actual() {
  switch (estado.vista_admin_actual) {
    case 'tablero':
      renderizar_tablero();
      break;
    case 'inmuebles':
      renderizar_inmuebles();
      break;
    case 'detalle':
      renderizar_detalle(estado.inmueble_detalle_id);
      break;
    case 'usuarios':
      renderizar_usuarios();
      break;
  }
}

function actualizar_encabezado_admin(vista) {
  const titulos = {
    tablero: 'Panel de administración',
    inmuebles: 'Gestión de inmuebles',
    detalle: 'Detalle del inmueble',
    usuarios: 'Usuarios registrados',
  };

  const el_titulo = document.getElementById('titulo_vista_actual');
  const el_volver = document.getElementById('boton_volver');

  if (el_titulo) el_titulo.textContent = titulos[vista] || 'Panel de administración';
  if (el_volver) {
    el_volver.style.display = vista === 'detalle' ? 'flex' : 'none';
  }
}

/* ──────────────────────────────────────────────────────
   6. RENDERIZAR TABLERO
   ────────────────────────────────────────────────────── */
function actualizar_insignia_pendientes(cantidad) {
  const insignia = document.getElementById('insignia_pendientes');
  if (!insignia) return;
  insignia.textContent = String(cantidad);
  insignia.hidden = cantidad <= 0;
}

function renderizar_tablero() {
  const total_aprobadas = datos.inmuebles.filter((i) => i.estado === 'aprobado').length;
  const total_pendientes = datos.inmuebles.filter((i) => i.estado === 'pendiente').length;
  const total_rechazadas = datos.inmuebles.filter((i) => i.estado === 'rechazado').length;
  const total_inmuebles = datos.inmuebles.length;

  const el = (id, val) => {
    const node = document.getElementById(id);
    if (node) node.textContent = String(val);
  };

  el('stat_verificadas', total_aprobadas);
  el('stat_pendientes', total_pendientes);
  el('stat_rechazadas', total_rechazadas);
  el('stat_total', total_inmuebles);
  el('etiqueta_pendientes_tablero', `${total_pendientes} pendiente${total_pendientes === 1 ? '' : 's'}`);
  actualizar_insignia_pendientes(total_pendientes);

  const contenedor_pendientes = document.getElementById('lista_pendientes_tablero');
  if (!contenedor_pendientes) return;

  if (estado.cargando) {
    contenedor_pendientes.innerHTML = '<li style="padding:1rem 1.25rem;font-size:0.875rem;color:#9CA3AF;">Cargando inmuebles...</li>';
    return;
  }

  if (estado.error_carga) {
    contenedor_pendientes.innerHTML = `<li style="padding:1rem 1.25rem;font-size:0.875rem;color:#991B1B;">${escapar_html(estado.error_carga)}</li>`;
    return;
  }

  const pendientes = datos.inmuebles.filter((i) => i.estado === 'pendiente');
  contenedor_pendientes.innerHTML = pendientes.length
    ? pendientes
        .map(
          (i) => `
        <li class="lista_pendientes__item" data-ver-inmueble="${i.id}" role="button" tabindex="0">
          <div class="lista_pendientes__foto">
            <img src="${escapar_html(i.foto)}" alt="${escapar_html(i.nombre)}" loading="lazy" />
          </div>
          <div class="lista_pendientes__info">
            <p class="lista_pendientes__nombre">${escapar_html(i.nombre)}</p>
            <p class="lista_pendientes__meta">${escapar_html(i.ciudad)} · ${escapar_html(i.tipo)} · ${escapar_html(i.propietario)}</p>
          </div>
          <span class="lista_pendientes__fecha">${escapar_html(i.fecha)}</span>
        </li>
      `
        )
        .join('')
    : '<li style="padding:1rem 1.25rem;font-size:0.875rem;color:#9CA3AF;">Sin inmuebles pendientes de revisión</li>';
}

/* ──────────────────────────────────────────────────────
   7. RENDERIZAR INMUEBLES
   ────────────────────────────────────────────────────── */
function renderizar_inmuebles() {
  const filtrados = filtrar_inmuebles_lista();
  renderizar_tabla_inmuebles(filtrados);
  renderizar_cards_inmuebles(filtrados);
}

function filtrar_inmuebles_lista() {
  const termino = normalizar_texto(estado.busqueda_inmuebles);
  return datos.inmuebles.filter((i) => {
    const coincide_filtro = estado.filtro_inmuebles === 'todos' || i.estado === estado.filtro_inmuebles;
    const coincide_busqueda =
      !termino ||
      normalizar_texto(i.nombre).includes(termino) ||
      normalizar_texto(i.ciudad).includes(termino) ||
      normalizar_texto(i.localidad).includes(termino) ||
      normalizar_texto(i.propietario).includes(termino) ||
      normalizar_texto(i.correo_prop).includes(termino);
    return coincide_filtro && coincide_busqueda;
  });
}

function renderizar_tabla_inmuebles(lista) {
  const tbody = document.getElementById('cuerpo_tabla_inmuebles');
  if (!tbody) return;

  if (estado.cargando) {
    tbody.innerHTML = '<tr><td colspan="6" style="text-align:center;padding:1.5rem;color:#9CA3AF;font-size:0.875rem;">Cargando inmuebles...</td></tr>';
    return;
  }

  tbody.innerHTML =
    lista
      .map((i) => {
        const cfg = config_estado_inmueble[i.estado] || config_estado_inmueble.pendiente;
        return `
      <tr>
        <td>
          <div class="celda_inmueble">
            <div class="celda_inmueble__foto">
              <img src="${escapar_html(i.foto)}" alt="${escapar_html(i.nombre)}" loading="lazy" />
            </div>
            <div>
              <p class="celda_inmueble__nombre">${escapar_html(i.nombre)}</p>
              <p class="celda_inmueble__ubicacion">${escapar_html(i.ciudad)} · ${escapar_html(i.tipo)}</p>
            </div>
          </div>
        </td>
        <td>
          <p>${escapar_html(i.propietario)}</p>
          <p class="celda_meta">${escapar_html(i.correo_prop)}</p>
        </td>
        <td class="celda_precio">${escapar_html(i.precio_formateado)}${i.es_arriendo ? '<br><span class="celda_meta">/mes</span>' : `<br><span class="celda_meta">${escapar_html(i.modo)}</span>`}</td>
        <td>
          <span class="pildora_estado ${cfg.clase}">
            <span class="pildora_estado__punto" style="background-color:${cfg.color_punto}"></span>
            ${cfg.texto}
          </span>
        </td>
        <td class="celda_meta">${escapar_html(i.fecha)}</td>
        <td>
          <div class="celda_acciones">
            <button type="button" class="boton_accion boton_accion--ver" data-ver-inmueble="${i.id}" title="Ver detalle" aria-label="Ver inmueble ${escapar_html(i.nombre)}">
              <img src="../assets/iconos/documento.svg" alt="" />
            </button>
            <button type="button" class="boton_accion boton_accion--eliminar" data-eliminar-inmueble="${i.id}" title="Eliminar" aria-label="Eliminar inmueble ${escapar_html(i.nombre)}">
              <img src="../assets/iconos/cerrar.svg" alt="" />
            </button>
          </div>
        </td>
      </tr>
    `;
      })
      .join('') || '<tr><td colspan="6" style="text-align:center;padding:1.5rem;color:#9CA3AF;font-size:0.875rem;">Sin resultados</td></tr>';
}

function renderizar_cards_inmuebles(lista) {
  const contenedor = document.getElementById('cards_inmuebles_movil');
  if (!contenedor) return;

  if (estado.cargando) {
    contenedor.innerHTML = '<p style="text-align:center;padding:1.5rem;color:#9CA3AF;font-size:0.875rem;">Cargando inmuebles...</p>';
    return;
  }

  contenedor.innerHTML =
    lista
      .map((i) => {
        const cfg = config_estado_inmueble[i.estado] || config_estado_inmueble.pendiente;
        return `
      <article class="card_movil">
        <div class="card_movil__cabecera">
          <div class="card_movil__foto">
            <img src="${escapar_html(i.foto)}" alt="${escapar_html(i.nombre)}" loading="lazy" />
          </div>
          <div>
            <p class="card_movil__nombre">${escapar_html(i.nombre)}</p>
            <p class="card_movil__sub">${escapar_html(i.ciudad)} · ${escapar_html(i.tipo)}</p>
          </div>
        </div>
        <div class="card_movil__fila">
          <span class="card_movil__fila_label">Estado</span>
          <span class="pildora_estado ${cfg.clase}">
            <span class="pildora_estado__punto" style="background-color:${cfg.color_punto}"></span>
            ${cfg.texto}
          </span>
        </div>
        <div class="card_movil__fila">
          <span class="card_movil__fila_label">Precio</span>
          <span class="card_movil__precio">${escapar_html(i.precio_formateado)}${i.es_arriendo ? '/mes' : ''}</span>
        </div>
        <div class="card_movil__fila">
          <span class="card_movil__fila_label">Propietario</span>
          <span>${escapar_html(i.propietario)}</span>
        </div>
        <div class="card_movil__acciones card_movil__acciones--dos">
          <button type="button" class="card_movil__boton card_movil__boton--ver" data-ver-inmueble="${i.id}">
            <img src="../assets/iconos/documento.svg" alt="" /> Ver
          </button>
          <button type="button" class="card_movil__boton card_movil__boton--eliminar" data-eliminar-inmueble="${i.id}">
            <img src="../assets/iconos/cerrar.svg" alt="" /> Eliminar
          </button>
        </div>
      </article>
    `;
      })
      .join('') || '<p style="text-align:center;padding:1.5rem;color:#9CA3AF;font-size:0.875rem;">Sin resultados</p>';
}

function aplicar_filtro_estado(filtro, boton) {
  estado.filtro_inmuebles = filtro;
  document.querySelectorAll('#vista_inmuebles .boton_filtro').forEach((btn) => {
    btn.classList.remove('boton_filtro--activo');
  });
  if (boton) boton.classList.add('boton_filtro--activo');
  renderizar_inmuebles();
}

function filtrar_inmuebles() {
  const input = document.getElementById('buscador_inmuebles');
  if (input) {
    estado.busqueda_inmuebles = input.value;
    renderizar_inmuebles();
  }
}

/* ──────────────────────────────────────────────────────
   8. DETALLE DE INMUEBLE, ESTADO, IMÁGENES Y ELIMINACIÓN
   ────────────────────────────────────────────────────── */
function ver_detalle(inmueble_id) {
  estado.inmueble_detalle_id = Number(inmueble_id);
  estado.formulario_foto_abierto = false;
  cambiar_vista_admin('detalle');
}

function volver_a_listado() {
  estado.formulario_foto_abierto = false;
  cambiar_vista_admin('inmuebles');
}

function renderizar_detalle(inmueble_id) {
  const contenedor = document.getElementById('contenido_detalle');
  if (!contenedor) return;

  const inmueble = datos.inmuebles.find((i) => i.id === Number(inmueble_id));
  if (!inmueble) {
    contenedor.innerHTML = '<div class="panel_blanco"><div class="panel_blanco__cuerpo"><p style="color:#6B7280;font-size:0.875rem;">No se encontró el inmueble seleccionado.</p></div></div>';
    return;
  }

  const cfg = config_estado_inmueble[inmueble.estado] || config_estado_inmueble.pendiente;

  contenedor.innerHTML = `
    <!-- Estado y acciones -->
    <div class="panel_detalle_estado">
      <div class="panel_detalle_estado__fila">
        <div>
          <h2 style="font-family:var(--fuente_titulo);font-size:1.25rem;margin-bottom:0.35rem;color:var(--color_gris_oscuro);">${escapar_html(inmueble.nombre)}</h2>
          <span class="pildora_estado ${cfg.clase}" style="font-size:0.875rem;padding:0.375rem 0.875rem;">
            <span class="pildora_estado__punto" style="background-color:${cfg.color_punto}"></span>
            ${cfg.texto}
          </span>
        </div>
        <div class="panel_detalle_estado__acciones">
          <button type="button" class="boton_accion_detalle boton_accion_detalle--verificar" data-cambiar-estado="${inmueble.id}" data-nuevo-estado="aprobado" ${inmueble.estado === 'aprobado' ? 'disabled' : ''}>
            <img src="../assets/iconos/verificado.svg" alt="" /> Aprobar
          </button>
          <button type="button" class="boton_accion_detalle boton_accion_detalle--pendiente" data-cambiar-estado="${inmueble.id}" data-nuevo-estado="pendiente" ${inmueble.estado === 'pendiente' ? 'disabled' : ''}>
            <img src="../assets/iconos/reloj.svg" alt="" /> Pendiente
          </button>
          <button type="button" class="boton_accion_detalle boton_accion_detalle--rechazar" data-cambiar-estado="${inmueble.id}" data-nuevo-estado="rechazado" ${inmueble.estado === 'rechazado' ? 'disabled' : ''}>
            <img src="../assets/iconos/cerrar.svg" alt="" /> Rechazar
          </button>
          <button type="button" class="boton_accion_detalle boton_accion_detalle--eliminar" data-eliminar-inmueble="${inmueble.id}">
            <img src="../assets/iconos/cerrar.svg" alt="" /> Eliminar
          </button>
        </div>
      </div>
    </div>

    <!-- Cuadrícula detalle -->
    <div class="cuadricula_detalle">

      <!-- Columna principal -->
      <div class="cuadricula_detalle__principal" style="display:flex;flex-direction:column;gap:1rem;">

        <!-- Fotos -->
        <div class="panel_blanco">
          <div class="panel_blanco__encabezado">
            <h3 class="panel_blanco__titulo">Galería de fotos (${inmueble.imagenes.length})</h3>
            <button type="button" id="boton_toggle_agregar_foto" class="boton_agregar_foto"></button>
          </div>
          <div class="panel_blanco__cuerpo">
            <form id="formulario_agregar_foto" class="formulario_agregar_foto ${estado.formulario_foto_abierto ? '' : 'menu_usuario_admin--oculto'}">
              <input type="url" id="input_url_nueva_foto" placeholder="https://ejemplo.com/imagen.jpg" required />
              <button type="submit" class="boton_primario" style="flex:0 0 auto;">Guardar foto</button>
            </form>
            ${
              inmueble.imagenes.length > 0
                ? `<div class="galeria_admin">
                    ${inmueble.imagenes
                      .map(
                        (foto, idx) => `
                      <div class="galeria_admin__item">
                        <img src="${escapar_html(foto.url)}" alt="Foto ${idx + 1}" class="galeria_admin__imagen" loading="lazy" />
                        ${foto.portada || idx === 0 ? '<span class="galeria_admin__etiqueta">Principal</span>' : ''}
                        <div class="galeria_admin__superposicion">
                          <button type="button" class="galeria_admin__boton" data-eliminar-imagen="${foto.idImagen}" title="Eliminar foto" aria-label="Eliminar foto ${idx + 1}">
                            <img src="../assets/iconos/cerrar.svg" alt="Eliminar" />
                          </button>
                        </div>
                      </div>
                    `
                      )
                      .join('')}
                  </div>`
                : '<p style="font-size:0.875rem;color:#9CA3AF;">Este inmueble aún no tiene imágenes registradas.</p>'
            }
          </div>
        </div>

        <!-- Descripción -->
        <div class="panel_blanco">
          <div class="panel_blanco__encabezado">
            <h3 class="panel_blanco__titulo">Descripción y características</h3>
          </div>
          <div class="panel_blanco__cuerpo">
            <p style="font-size:0.875rem;line-height:1.7;color:#4B5563;">${escapar_html(inmueble.descripcion)}</p>
            <div class="grupo_chips_amenidad">
              ${
                inmueble.amenidades.length > 0
                  ? inmueble.amenidades.map((a) => `<span class="chip_amenidad_detalle">${escapar_html(a)}</span>`).join('')
                  : '<span style="font-size:0.8rem;color:#9CA3AF;">Sin características asociadas</span>'
              }
            </div>
          </div>
        </div>
        <!-- Validación documental -->
        <div id="panel_documentos_admin" class="panel_blanco">
          <div class="panel_blanco__encabezado">
            <h3 class="panel_blanco__titulo">Validación documental</h3>
          </div>
          <div class="panel_blanco__cuerpo" id="cuerpo_documentos_admin">
            <p style="font-size:0.875rem;color:#6B7280;">Cargando documentos del inmueble...</p>
          </div>
        </div>


      </div>

      <!-- Columna lateral -->
      <div class="cuadricula_detalle__lateral" style="display:flex;flex-direction:column;gap:1rem;">

        <!-- Información general -->
        <div class="panel_blanco">
          <div class="panel_blanco__encabezado">
            <h3 class="panel_blanco__titulo">Información</h3>
          </div>
          <div class="panel_blanco__cuerpo">
            <div class="lista_detalles">
              <div class="lista_detalles__item">
                <img src="../assets/iconos/mapa.svg" alt="" class="lista_detalles__icono" />
                <div>
                  <p class="lista_detalles__etiqueta">Ciudad / Localidad</p>
                  <p class="lista_detalles__valor">${escapar_html(inmueble.ciudad)} · ${escapar_html(inmueble.localidad)}</p>
                </div>
              </div>
              <div class="lista_detalles__item">
                <img src="../assets/iconos/mapa.svg" alt="" class="lista_detalles__icono" />
                <div>
                  <p class="lista_detalles__etiqueta">Dirección</p>
                  <p class="lista_detalles__valor">${escapar_html(inmueble.direccion)}</p>
                </div>
              </div>
              <div class="lista_detalles__item">
                <img src="../assets/iconos/edificio.svg" alt="" class="lista_detalles__icono" />
                <div>
                  <p class="lista_detalles__etiqueta">Tipo y modalidad</p>
                  <p class="lista_detalles__valor">${escapar_html(inmueble.tipo)} · ${escapar_html(inmueble.modo)}</p>
                </div>
              </div>
              <div class="lista_detalles__item">
                <img src="../assets/iconos/regla.svg" alt="" class="lista_detalles__icono" />
                <div>
                  <p class="lista_detalles__etiqueta">Área</p>
                  <p class="lista_detalles__valor">${inmueble.area} m²</p>
                </div>
              </div>
              <div class="lista_detalles__item">
                <img src="../assets/iconos/dinero.svg" alt="" class="lista_detalles__icono" />
                <div>
                  <p class="lista_detalles__etiqueta">${inmueble.es_arriendo ? 'Precio/mes' : 'Precio'}</p>
                  <p class="lista_detalles__valor">${escapar_html(inmueble.precio_formateado)}</p>
                </div>
              </div>
              ${
                inmueble.habitaciones > 0
                  ? `<div class="lista_detalles__item">
                      <img src="../assets/iconos/casa.svg" alt="" class="lista_detalles__icono" />
                      <div>
                        <p class="lista_detalles__etiqueta">Habitaciones</p>
                        <p class="lista_detalles__valor">${inmueble.habitaciones}</p>
                      </div>
                    </div>`
                  : ''
              }
              <div class="lista_detalles__item">
                <img src="../assets/iconos/info.svg" alt="" class="lista_detalles__icono" />
                <div>
                  <p class="lista_detalles__etiqueta">Baños / Pisos / Estrato</p>
                  <p class="lista_detalles__valor">${inmueble.banos} baños · ${inmueble.pisos} piso(s) · Estrato ${inmueble.estrato}</p>
                </div>
              </div>
              <div class="lista_detalles__item">
                <img src="../assets/iconos/reloj.svg" alt="" class="lista_detalles__icono" />
                <div>
                  <p class="lista_detalles__etiqueta">Fecha de publicación</p>
                  <p class="lista_detalles__valor">${escapar_html(inmueble.fecha)}</p>
                </div>
              </div>
            </div>
          </div>
        </div>

        <!-- Propietario -->
        <div class="panel_blanco">
          <div class="panel_blanco__encabezado">
            <h3 class="panel_blanco__titulo">Propietario</h3>
          </div>
          <div class="panel_blanco__cuerpo">
            <div class="info_propietario">
              <div class="info_propietario__avatar">${
                inmueble.foto_prop
                  ? `<img src="${escapar_html(inmueble.foto_prop)}" alt="${escapar_html(inmueble.propietario)}" style="width:100%;height:100%;object-fit:cover;border-radius:50%;" onerror="this.parentElement.textContent='${escapar_html(obtener_iniciales(inmueble.propietario))}'" />`
                  : escapar_html(obtener_iniciales(inmueble.propietario))
              }</div>
              <div>
                <p class="info_propietario__nombre">${escapar_html(inmueble.propietario)}</p>
                <p class="info_propietario__cargo">Propietario registrado</p>
              </div>
            </div>
            ${
              inmueble.observacion_rechazo
                ? `<p style="margin-top:0.75rem;padding:0.6rem;border-radius:0.5rem;background:#FEF2F2;color:#991B1B;font-size:0.8rem;"><strong>Observación:</strong> ${escapar_html(inmueble.observacion_rechazo)}</p>`
                : ''
            }
            <div class="info_propietario__contacto">
              <div class="info_propietario__linea">
                <img src="../assets/iconos/correo.svg" alt="" />
                <span>${escapar_html(inmueble.correo_prop)}</span>
              </div>
              <div class="info_propietario__linea">
                <img src="../assets/iconos/telefono.svg" alt="" />
                <span>${escapar_html(inmueble.telefono_prop)}</span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  `;

  const btn_toggle_foto = document.getElementById('boton_toggle_agregar_foto');
  if (btn_toggle_foto) {
    btn_toggle_foto.addEventListener('click', () => {
      estado.formulario_foto_abierto = !estado.formulario_foto_abierto;
      const form = document.getElementById('formulario_agregar_foto');
      if (form) form.classList.toggle('menu_usuario_admin--oculto', !estado.formulario_foto_abierto);
    });
  }

  const form_foto = document.getElementById('formulario_agregar_foto');
  if (form_foto) {
    form_foto.addEventListener('submit', async (e) => {
      e.preventDefault();
      await agregar_imagen_inmueble(inmueble.id);
    });
  }

  void cargar_documentos_admin(inmueble.id);
}

async function cargar_documentos_admin(inmueble_id) {
  const cuerpo = document.getElementById('cuerpo_documentos_admin');
  if (!cuerpo) return;

  try {
    const resumen = await fetch_api(`/DocumentoInmueble/inmueble/${inmueble_id}`);
    const docs = Array.isArray(resumen?.documentosSubidos) ? resumen.documentosSubidos : [];
    const faltantes = Array.isArray(resumen?.tiposFaltantes) ? resumen.tiposFaltantes : [];

    const estadoResumen = resumen?.listoParaAprobar
      ? `<span style="color:#166534;font-weight:700;">✓ Listo para aprobar (${resumen.obligatoriosAprobados}/${resumen.totalObligatorios} obligatorios aprobados)</span>`
      : `<span style="color:#92400E;font-weight:700;">⏳ Pendiente (${resumen?.obligatoriosAprobados ?? 0}/${resumen?.totalObligatorios ?? 0} obligatorios aprobados)</span>`;

    const htmlDocs = docs.length
      ? docs.map((d) => {
          const colores = {
            aprobado: 'background:#DCFCE7;color:#166534;',
            rechazado: 'background:#FEE2E2;color:#991B1B;',
            pendiente: 'background:#FEF3C7;color:#92400E;',
          };
          const estiloBadge = colores[d.estadoValidacion] || colores.pendiente;
          return `
            <div style="border:1px solid #E5E7EB;border-radius:0.5rem;padding:0.75rem;display:flex;flex-direction:column;gap:0.5rem;">
              <div style="display:flex;justify-content:space-between;align-items:center;gap:0.5rem;flex-wrap:wrap;">
                <div>
                  <strong style="font-size:0.88rem;color:#111827;">${escapar_html(d.nombreTipoDocumento || 'Documento')}</strong>
                  ${d.esObligatorio ? '<span style="font-size:0.72rem;color:#991B1B;margin-left:0.35rem;">(Obligatorio)</span>' : ''}
                  <p style="font-size:0.78rem;color:#6B7280;margin:0.15rem 0 0;">${escapar_html(d.nombreOriginal || 'Archivo adjunto')}</p>
                </div>
                <span style="font-size:0.75rem;font-weight:700;padding:0.2rem 0.6rem;border-radius:999px;${estiloBadge}">
                  ${escapar_html(d.estadoValidacion)}
                </span>
              </div>
              ${d.observacion ? `<p style="font-size:0.8rem;color:#991B1B;margin:0;"><strong>Observación:</strong> ${escapar_html(d.observacion)}</p>` : ''}
              <div style="display:flex;gap:0.5rem;flex-wrap:wrap;">
                <button type="button" class="boton_accion boton_accion--neutro" onclick="ver_documento_admin(${d.idDocumento})">Ver documento</button>
                <button type="button" class="boton_accion boton_accion--aprobar" onclick="revisar_documento_admin(${d.idDocumento}, 'aprobado', ${inmueble_id})">Aprobar</button>
                <button type="button" class="boton_accion boton_accion--rechazar" onclick="revisar_documento_admin(${d.idDocumento}, 'rechazado', ${inmueble_id})">Rechazar</button>
              </div>
            </div>
          `;
        }).join('')
      : '<p style="font-size:0.85rem;color:#9CA3AF;">El vendedor aún no ha subido documentos.</p>';

    const htmlFaltantes = faltantes.length
      ? `<div style="margin-top:0.75rem;padding-top:0.75rem;border-top:1px dashed #E5E7EB;">
          <p style="font-size:0.8rem;font-weight:600;color:#6B7280;margin-bottom:0.35rem;">Documentos faltantes por subir:</p>
          <ul style="margin:0;padding-left:1.25rem;font-size:0.8rem;color:#6B7280;">
            ${faltantes.map((f) => `<li>${escapar_html(f.nombre)} ${f.esObligatorio ? '(Obligatorio)' : '(Opcional)'}</li>`).join('')}
          </ul>
        </div>`
      : '';

    cuerpo.innerHTML = `
      <p style="font-size:0.85rem;margin-bottom:0.75rem;">${estadoResumen}</p>
      <div style="display:flex;flex-direction:column;gap:0.65rem;">${htmlDocs}</div>
      ${htmlFaltantes}
    `;
  } catch (error) {
    console.error(error);
    cuerpo.innerHTML = '<p style="font-size:0.85rem;color:#DC2626;">No se pudieron cargar los documentos del inmueble.</p>';
  }
}

async function ver_documento_admin(idDocumento) {
  try {
    const token = localStorage.getItem('token');
    const resp = await fetch(`${API_BASE}/DocumentoInmueble/${idDocumento}/descargar`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!resp.ok) {
      throw new Error(await resp.text() || 'No se pudo descargar el documento.');
    }
    const blob = await resp.blob();
    const urlTemporal = URL.createObjectURL(blob);
    window.open(urlTemporal, '_blank', 'noopener');
    setTimeout(() => URL.revokeObjectURL(urlTemporal), 60000);
  } catch (error) {
    mostrar_notificacion(error.message || 'Error al abrir el documento.', 'error');
  }
}

async function revisar_documento_admin(idDocumento, estadoValidacion, inmuebleId) {
  let observacion = null;
  if (estadoValidacion === 'rechazado') {
    observacion = window.prompt('Indica el motivo del rechazo del documento (obligatorio):');
    if (observacion === null) return;
    observacion = observacion.trim();
    if (!observacion) {
      mostrar_notificacion('Debes indicar una observación para rechazar el documento.', 'error');
      return;
    }
  }

  try {
    await fetch_api(`/DocumentoInmueble/${idDocumento}/revisar`, {
      method: 'PATCH',
      body: JSON.stringify({ estadoValidacion, observacion }),
    });
    mostrar_notificacion(`Documento ${estadoValidacion} correctamente.`, 'exito');
    await recargar_inmuebles();
    await cargar_documentos_admin(inmuebleId);
  } catch (error) {
    mostrar_notificacion(error.message || 'No se pudo revisar el documento.', 'error');
  }
}

async function cambiar_estado_inmueble(inmueble_id, categoria_estado) {
  const idEstado = obtener_id_estado_por_categoria(categoria_estado);
  let observacionRechazo = null;
  if (categoria_estado === 'rechazado') {
    const entrada = window.prompt('Motivo del rechazo de la publicación (opcional):');
    if (entrada === null) return;
    observacionRechazo = entrada.trim() || null;
  }

  try {
    await fetch_api(`/Inmueble/${inmueble_id}/estado`, {
      method: 'PATCH',
      body: JSON.stringify({ idEstado, observacionRechazo }),
    });

    await recargar_inmuebles();
    renderizar_tablero();
    renderizar_detalle(inmueble_id);
    mostrar_notificacion(`Estado actualizado a "${config_estado_inmueble[categoria_estado]?.texto || categoria_estado}".`, 'exito');
  } catch (error) {
    console.error(error);
    mostrar_notificacion(error.message || 'No se pudo actualizar el estado del inmueble.', 'error');
  }
}

async function agregar_imagen_inmueble(inmueble_id) {
  const input = document.getElementById('input_url_nueva_foto');
  const url = input?.value?.trim();
  if (!url) return;

  const inmueble = datos.inmuebles.find((i) => i.id === Number(inmueble_id));
  const es_portada = !inmueble || inmueble.imagenes.length === 0;

  try {
    await fetch_api('/Imagen', {
      method: 'POST',
      body: JSON.stringify({
        url,
        portada: es_portada,
        idInmueble: Number(inmueble_id),
      }),
    });

    estado.formulario_foto_abierto = false;
    await recargar_inmuebles();
    renderizar_detalle(inmueble_id);
    renderizar_tablero();
    mostrar_notificacion('Imagen agregada correctamente.', 'exito');
  } catch (error) {
    console.error(error);
    mostrar_notificacion(error.message || 'No se pudo agregar la imagen.', 'error');
  }
}

async function eliminar_imagen_inmueble(idImagen) {
  const confirmado = await confirmar_accion_admin({
    titulo: 'Eliminar fotografía',
    mensaje: '¿Eliminar esta fotografía del inmueble?',
    subtexto: 'La imagen dejará de mostrarse en la publicación.',
    texto_confirmar: 'Eliminar foto',
  });
  if (!confirmado) return;

  try {
    await fetch_api(`/Imagen/${idImagen}`, { method: 'DELETE' });
    await recargar_inmuebles();
    renderizar_detalle(estado.inmueble_detalle_id);
    renderizar_tablero();
    mostrar_notificacion('Imagen eliminada.', 'exito');
  } catch (error) {
    console.error(error);
    mostrar_notificacion(error.message || 'No se pudo eliminar la imagen.', 'error');
  }
}

async function confirmar_eliminar_inmueble(inmueble_id) {
  const inmueble = datos.inmuebles.find((i) => i.id === Number(inmueble_id));
  if (!inmueble) return;

  const confirmado = await confirmar_accion_admin({
    titulo: 'Eliminar inmueble',
    mensaje: `¿Eliminar "${inmueble.nombre}"?`,
    subtexto: 'Esta acción eliminará el inmueble y sus datos asociados de forma permanente.',
    texto_confirmar: 'Eliminar',
  });
  if (!confirmado) return;

  try {
    await fetch_api(`/Inmueble/${inmueble.id}`, { method: 'DELETE' });
    await recargar_inmuebles();
    mostrar_notificacion('Inmueble eliminado correctamente.', 'exito');

    if (estado.vista_admin_actual === 'detalle') {
      cambiar_vista_admin('inmuebles');
    } else {
      renderizar_tablero();
      renderizar_inmuebles();
    }
  } catch (error) {
    console.error(error);
    mostrar_notificacion(error.message || 'No se pudo eliminar el inmueble.', 'error');
  }
}

/* ──────────────────────────────────────────────────────
   9. RENDERIZAR Y GESTIONAR USUARIOS
   ────────────────────────────────────────────────────── */
function renderizar_usuarios() {
  const filtrados = filtrar_usuarios_lista();
  renderizar_tabla_usuarios(filtrados);
  renderizar_cards_usuarios(filtrados);
}

function filtrar_usuarios_lista() {
  const termino = normalizar_texto(estado.busqueda_usuarios);
  return datos.usuarios.filter((u) => {
    const coincide_filtro = estado.filtro_usuarios === 'todos' || String(u.idRol) === String(estado.filtro_usuarios);
    const coincide_busqueda =
      !termino ||
      normalizar_texto(u.nombre).includes(termino) ||
      normalizar_texto(u.correo).includes(termino) ||
      normalizar_texto(u.telefono).includes(termino);
    return coincide_filtro && coincide_busqueda;
  });
}

function obtener_estilo_rol(idRol) {
  if (idRol === 1) return { clase: 'pildora_estado--administrador', color: '#7C3AED' };
  if (idRol === 2) return { clase: 'pildora_estado--propietario', color: '#2C2C2C' };
  return { clase: 'pildora_estado--comprador', color: '#C9A84C' };
}

function renderizar_tabla_usuarios(lista) {
  const tbody = document.getElementById('cuerpo_tabla_usuarios');
  if (!tbody) return;

  if (estado.cargando) {
    tbody.innerHTML = '<tr><td colspan="6" style="text-align:center;padding:1.5rem;color:#9CA3AF;font-size:0.875rem;">Cargando usuarios...</td></tr>';
    return;
  }

  const idActual = estado.usuario_actual?.idUsuario;

  tbody.innerHTML =
    lista
      .map((u) => {
        const rol_estilo = obtener_estilo_rol(u.idRol);
        const es_actual = idActual === u.id;
        return `
      <tr>
        <td>
          <div class="celda_usuario">
            <div class="celda_usuario__avatar">${escapar_html(u.iniciales)}</div>
            <div>
              <p class="celda_usuario__nombre">${escapar_html(u.nombre)}</p>
              <p class="celda_usuario__correo">${escapar_html(u.correo)}</p>
            </div>
          </div>
        </td>
        <td>
          <span class="pildora_estado ${rol_estilo.clase}">
            <span class="pildora_estado__punto" style="background-color:${rol_estilo.color}"></span>
            ${escapar_html(u.rol_nombre)}
          </span>
        </td>
        <td class="celda_meta">${escapar_html(u.telefono)}</td>
        <td>
          <span class="pildora_estado ${u.confirmado ? 'pildora_estado--verificada' : 'pildora_estado--pendiente'}">
            ${u.confirmado ? 'Confirmada' : 'Pendiente'}
          </span>
        </td>
        <td class="celda_meta">${escapar_html(u.fecha_registro)}</td>
        <td>
          <div class="celda_acciones">
            <button type="button" class="boton_accion boton_accion--ver" data-ver-usuario="${u.id}" title="Ver usuario" aria-label="Ver usuario ${escapar_html(u.nombre)}">
              <img src="../assets/iconos/usuario.svg" alt="" />
            </button>
            <button type="button" class="boton_accion boton_accion--eliminar" data-eliminar-usuario="${u.id}" title="${es_actual ? 'No puedes eliminar tu propia cuenta aquí' : 'Eliminar usuario'}" aria-label="Eliminar usuario ${escapar_html(u.nombre)}" ${es_actual ? 'disabled' : ''}>
              <img src="../assets/iconos/cerrar.svg" alt="" />
            </button>
          </div>
        </td>
      </tr>
    `;
      })
      .join('') || '<tr><td colspan="6" style="text-align:center;padding:1.5rem;color:#9CA3AF;font-size:0.875rem;">Sin usuarios</td></tr>';
}

function renderizar_cards_usuarios(lista) {
  const contenedor = document.getElementById('cards_usuarios_movil');
  if (!contenedor) return;

  if (estado.cargando) {
    contenedor.innerHTML = '<p style="text-align:center;padding:1.5rem;color:#9CA3AF;font-size:0.875rem;">Cargando usuarios...</p>';
    return;
  }

  const idActual = estado.usuario_actual?.idUsuario;

  contenedor.innerHTML =
    lista
      .map((u) => {
        const es_actual = idActual === u.id;
        return `
      <article class="card_usuario_movil">
        <div class="card_usuario_movil__cabecera">
          <div class="card_usuario_movil__avatar">${escapar_html(u.iniciales)}</div>
          <div>
            <p class="card_usuario_movil__nombre">${escapar_html(u.nombre)}</p>
            <p class="card_usuario_movil__correo">${escapar_html(u.correo)} · ${escapar_html(u.rol_nombre)}</p>
          </div>
        </div>
        <div class="card_usuario_movil__requisitos">
          <span class="card_usuario_movil__req card_usuario_movil__req--neutral">Tel: ${escapar_html(u.telefono)}</span>
          <span class="card_usuario_movil__req ${u.confirmado ? 'card_usuario_movil__req--confirmada' : 'card_usuario_movil__req--pendiente'}">${u.confirmado ? 'Cuenta confirmada' : 'Pendiente confirmación'}</span>
        </div>
        <div class="card_movil__acciones card_movil__acciones--dos" style="margin-top:0.75rem;">
          <button type="button" class="card_movil__boton card_movil__boton--ver" data-ver-usuario="${u.id}">
            <img src="../assets/iconos/usuario.svg" alt="" /> Ver
          </button>
          <button type="button" class="card_movil__boton card_movil__boton--eliminar" data-eliminar-usuario="${u.id}" ${es_actual ? 'disabled' : ''}>
            <img src="../assets/iconos/cerrar.svg" alt="" /> Eliminar
          </button>
        </div>
      </article>
    `;
      })
      .join('') || '<p style="text-align:center;padding:1.5rem;color:#9CA3AF;font-size:0.875rem;">Sin usuarios</p>';
}

function handle_filtrar_usuarios() {
  const input = document.getElementById('buscador_usuarios');
  if (input) {
    estado.busqueda_usuarios = input.value;
    renderizar_usuarios();
  }
}

function aplicar_filtro_usuarios(rol, boton) {
  estado.filtro_usuarios = rol;
  document.querySelectorAll('#vista_usuarios .boton_filtro').forEach((btn) => {
    btn.classList.remove('boton_filtro--activo');
  });
  if (boton) boton.classList.add('boton_filtro--activo');
  renderizar_usuarios();
}

async function ver_usuario(usuario_id) {
  let usuario = datos.usuarios.find((u) => u.id === Number(usuario_id));

  try {
    const detalle = await fetch_api(`/Usuario/${usuario_id}`);
    if (detalle) {
      usuario = mapear_usuario(detalle);
    }
  } catch (error) {
    console.warn('No se pudo refrescar el usuario individual, usando caché local:', error);
  }

  if (!usuario) return;

  const cantidad_inmuebles = datos.inmuebles.filter((i) => i.idUsuario === usuario.id).length;
  const cuerpo = document.getElementById('modal_usuario_cuerpo');
  const modal = document.getElementById('modal_usuario_admin');
  if (!cuerpo || !modal) return;

  cuerpo.innerHTML = `
    <div class="info_propietario" style="margin-bottom:1rem;">
      <div class="info_propietario__avatar">${escapar_html(usuario.iniciales)}</div>
      <div>
        <p class="info_propietario__nombre">${escapar_html(usuario.nombre)}</p>
        <p class="info_propietario__cargo">${escapar_html(usuario.rol_nombre)}</p>
      </div>
    </div>
    <div class="lista_detalles">
      <div class="lista_detalles__item">
        <img src="../assets/iconos/correo.svg" alt="" class="lista_detalles__icono" />
        <div>
          <p class="lista_detalles__etiqueta">Correo</p>
          <p class="lista_detalles__valor">${escapar_html(usuario.correo)}</p>
        </div>
      </div>
      <div class="lista_detalles__item">
        <img src="../assets/iconos/telefono.svg" alt="" class="lista_detalles__icono" />
        <div>
          <p class="lista_detalles__etiqueta">Teléfono</p>
          <p class="lista_detalles__valor">${escapar_html(usuario.telefono)}</p>
        </div>
      </div>
      <div class="lista_detalles__item">
        <img src="../assets/iconos/verificado.svg" alt="" class="lista_detalles__icono" />
        <div>
          <p class="lista_detalles__etiqueta">Estado de cuenta</p>
          <p class="lista_detalles__valor">${usuario.confirmado ? 'Confirmada' : 'Pendiente de confirmación'}</p>
        </div>
      </div>
      <div class="lista_detalles__item">
        <img src="../assets/iconos/reloj.svg" alt="" class="lista_detalles__icono" />
        <div>
          <p class="lista_detalles__etiqueta">Fecha de registro</p>
          <p class="lista_detalles__valor">${escapar_html(usuario.fecha_registro)}</p>
        </div>
      </div>
      <div class="lista_detalles__item">
        <img src="../assets/iconos/edificio.svg" alt="" class="lista_detalles__icono" />
        <div>
          <p class="lista_detalles__etiqueta">Inmuebles publicados</p>
          <p class="lista_detalles__valor">${cantidad_inmuebles}</p>
        </div>
      </div>
    </div>
  `;

  modal.classList.remove('modal_admin--oculto');
}

let resolver_confirmacion_admin = null;

function cerrar_modal_confirmacion(resultado = false) {
  const modal = document.getElementById('modal_confirmacion_admin');
  if (modal) modal.classList.add('modal_admin--oculto');

  if (resolver_confirmacion_admin) {
    const resolver = resolver_confirmacion_admin;
    resolver_confirmacion_admin = null;
    resolver(Boolean(resultado));
  }
}

function confirmar_accion_admin({
  titulo = 'Confirmar acción',
  mensaje = '¿Deseas continuar con esta acción?',
  subtexto = 'Esta acción no se puede deshacer.',
  texto_confirmar = 'Confirmar',
} = {}) {
  if (resolver_confirmacion_admin) {
    cerrar_modal_confirmacion(false);
  }

  const modal = document.getElementById('modal_confirmacion_admin');
  const el_titulo = document.getElementById('modal_confirmacion_titulo');
  const el_mensaje = document.getElementById('modal_confirmacion_mensaje');
  const el_subtexto = document.getElementById('modal_confirmacion_subtexto');
  const btn_aceptar = document.getElementById('modal_confirmacion_aceptar');
  const btn_cancelar = document.getElementById('modal_confirmacion_cancelar');

  if (!modal || !el_mensaje || !btn_aceptar) {
    return Promise.resolve(false);
  }

  if (el_titulo) el_titulo.textContent = titulo;
  el_mensaje.textContent = mensaje;
  if (el_subtexto) {
    el_subtexto.textContent = subtexto || '';
    el_subtexto.hidden = !subtexto;
  }
  btn_aceptar.textContent = texto_confirmar;

  modal.classList.remove('modal_admin--oculto');
  btn_cancelar?.focus();

  return new Promise((resolve) => {
    resolver_confirmacion_admin = resolve;
  });
}

function cerrar_modal_usuario() {
  const modal = document.getElementById('modal_usuario_admin');
  if (modal) modal.classList.add('modal_admin--oculto');
}

function limpiar_errores_crear_admin() {
  const campos = [
    ['nuevo_admin_nombre', 'error_nuevo_admin_nombre'],
    ['nuevo_admin_correo', 'error_nuevo_admin_correo'],
    ['nuevo_admin_telefono', 'error_nuevo_admin_telefono'],
    ['nuevo_admin_contrasena', 'error_nuevo_admin_contrasena'],
    ['nuevo_admin_confirmar', 'error_nuevo_admin_confirmar'],
  ];

  campos.forEach(([idCampo, idError]) => {
    const campo = document.getElementById(idCampo);
    const error = document.getElementById(idError);
    if (campo) campo.classList.remove('campo_modal_invalido');
    if (error) {
      error.textContent = '';
      error.hidden = true;
    }
  });

  const alerta = document.getElementById('alerta_crear_admin_general');
  if (alerta) {
    alerta.textContent = '';
    alerta.hidden = true;
  }
}

function mostrar_error_crear_admin(idCampo, idError, mensaje) {
  const campo = document.getElementById(idCampo);
  const error = document.getElementById(idError);
  if (campo) campo.classList.add('campo_modal_invalido');
  if (error) {
    error.textContent = mensaje;
    error.hidden = false;
  }
}

function abrir_modal_crear_admin() {
  if (estado.usuario_actual?.idRol !== 1) {
    mostrar_notificacion('Solo un administrador con sesión activa puede crear otro administrador.', 'error');
    return;
  }

  const form = document.getElementById('formulario_crear_admin');
  const modal = document.getElementById('modal_crear_admin');
  if (!form || !modal) return;

  form.reset();
  limpiar_errores_crear_admin();
  modal.classList.remove('modal_admin--oculto');
  document.getElementById('nuevo_admin_nombre')?.focus();
}

function cerrar_modal_crear_admin() {
  const modal = document.getElementById('modal_crear_admin');
  if (modal) modal.classList.add('modal_admin--oculto');
}

async function manejar_crear_admin(evento) {
  evento.preventDefault();

  if (estado.usuario_actual?.idRol !== 1) {
    mostrar_notificacion('Solo un administrador con sesión activa puede crear otro administrador.', 'error');
    return;
  }

  limpiar_errores_crear_admin();

  const campoNombre = document.getElementById('nuevo_admin_nombre');
  const campoCorreo = document.getElementById('nuevo_admin_correo');
  const campoTelefono = document.getElementById('nuevo_admin_telefono');
  const campoContrasena = document.getElementById('nuevo_admin_contrasena');
  const campoConfirmar = document.getElementById('nuevo_admin_confirmar');
  const alertaGeneral = document.getElementById('alerta_crear_admin_general');
  const botonSubmit = document.getElementById('boton_submit_crear_admin');

  const nombre = campoNombre?.value.trim() || '';
  const correo = campoCorreo?.value.trim() || '';
  const telefono = campoTelefono?.value.trim() || '';
  const contrasena = campoContrasena?.value || '';
  const confirmar = campoConfirmar?.value || '';

  let primerInvalido = null;

  if (!nombre) {
    mostrar_error_crear_admin('nuevo_admin_nombre', 'error_nuevo_admin_nombre', 'Ingresa el nombre completo.');
    primerInvalido = primerInvalido || campoNombre;
  } else if (nombre.length < 2) {
    mostrar_error_crear_admin('nuevo_admin_nombre', 'error_nuevo_admin_nombre', 'El nombre debe tener al menos 2 caracteres.');
    primerInvalido = primerInvalido || campoNombre;
  }

  if (!correo) {
    mostrar_error_crear_admin('nuevo_admin_correo', 'error_nuevo_admin_correo', 'Ingresa el correo electrónico.');
    primerInvalido = primerInvalido || campoCorreo;
  } else if (!campoCorreo.checkValidity()) {
    mostrar_error_crear_admin('nuevo_admin_correo', 'error_nuevo_admin_correo', 'Ingresa un correo electrónico válido.');
    primerInvalido = primerInvalido || campoCorreo;
  }

  const digitosTelefono = telefono.replace(/\D/g, '');
  if (!telefono) {
    mostrar_error_crear_admin('nuevo_admin_telefono', 'error_nuevo_admin_telefono', 'Ingresa un número de teléfono.');
    primerInvalido = primerInvalido || campoTelefono;
  } else if (digitosTelefono.length < 7 || !/^[+\d\s()-]+$/.test(telefono)) {
    mostrar_error_crear_admin('nuevo_admin_telefono', 'error_nuevo_admin_telefono', 'Ingresa un teléfono válido (mínimo 7 dígitos).');
    primerInvalido = primerInvalido || campoTelefono;
  }

  if (!contrasena) {
    mostrar_error_crear_admin('nuevo_admin_contrasena', 'error_nuevo_admin_contrasena', 'Ingresa una contraseña.');
    primerInvalido = primerInvalido || campoContrasena;
  } else if (contrasena.length < 8) {
    mostrar_error_crear_admin('nuevo_admin_contrasena', 'error_nuevo_admin_contrasena', 'La contraseña debe tener al menos 8 caracteres.');
    primerInvalido = primerInvalido || campoContrasena;
  }

  if (!confirmar) {
    mostrar_error_crear_admin('nuevo_admin_confirmar', 'error_nuevo_admin_confirmar', 'Confirma la contraseña.');
    primerInvalido = primerInvalido || campoConfirmar;
  } else if (contrasena !== confirmar) {
    mostrar_error_crear_admin('nuevo_admin_confirmar', 'error_nuevo_admin_confirmar', 'Las contraseñas no coinciden.');
    primerInvalido = primerInvalido || campoConfirmar;
  }

  if (primerInvalido) {
    primerInvalido.focus();
    return;
  }

  if (botonSubmit) {
    botonSubmit.disabled = true;
    botonSubmit.textContent = 'Creando...';
  }

  try {
    await fetch_api('/Auth/Register', {
      method: 'POST',
      headers: {
        'X-App-Origin': globalThis.location.origin,
      },
      body: JSON.stringify({
        nombre,
        correo,
        telefono,
        contraseña: contrasena,
        idRol: 1,
      }),
    });

    const usuariosResp = await fetch_api('/Usuario');
    datos.usuarios = Array.isArray(usuariosResp) ? usuariosResp.map(mapear_usuario) : [];
    renderizar_usuarios();
    cerrar_modal_crear_admin();
    mostrar_notificacion('Administrador creado. Se envió el correo de verificación para activar su cuenta.', 'exito');
  } catch (error) {
    console.error(error);
    const mensaje = error.message || 'No se pudo crear el usuario administrador.';
    if (alertaGeneral) {
      alertaGeneral.textContent = mensaje;
      alertaGeneral.hidden = false;
    }
    mostrar_notificacion(mensaje, 'error');
  } finally {
    if (botonSubmit) {
      botonSubmit.disabled = false;
      botonSubmit.textContent = 'Crear administrador';
    }
  }
}

async function eliminar_usuario(usuario_id) {
  const usuario = datos.usuarios.find((u) => u.id === Number(usuario_id));
  if (!usuario) return;

  if (estado.usuario_actual?.idUsuario === usuario.id) {
    mostrar_notificacion('No puedes eliminar tu propia cuenta desde el panel.', 'error');
    return;
  }

  const confirmado = await confirmar_accion_admin({
    titulo: 'Eliminar usuario',
    mensaje: `¿Eliminar al usuario "${usuario.nombre}"?`,
    subtexto: 'Esta acción no se puede deshacer.',
    texto_confirmar: 'Eliminar',
  });
  if (!confirmado) return;

  try {
    await fetch_api(`/Usuario/${usuario.id}`, { method: 'DELETE' });
    const usuariosResp = await fetch_api('/Usuario');
    datos.usuarios = Array.isArray(usuariosResp) ? usuariosResp.map(mapear_usuario) : [];
    renderizar_usuarios();
    mostrar_notificacion('Usuario eliminado correctamente.', 'exito');
  } catch (error) {
    console.error(error);
    mostrar_notificacion(error.message || 'No se pudo eliminar el usuario.', 'error');
  }
}

/* ──────────────────────────────────────────────────────
   10. MENÚ DE USUARIO (CERRAR SESIÓN)
   ────────────────────────────────────────────────────── */
function alternar_menu_usuario_admin() {
  estado.menu_usuario_admin_abierto = !estado.menu_usuario_admin_abierto;

  const menu = document.getElementById('menu_usuario_admin');
  const boton = document.getElementById('boton_menu_usuario_admin');

  if (menu) {
    menu.classList.toggle('menu_usuario_admin--oculto', !estado.menu_usuario_admin_abierto);
  }
  if (boton) {
    boton.setAttribute('aria-expanded', String(estado.menu_usuario_admin_abierto));
  }
}

function cerrar_menu_usuario_admin() {
  if (!estado.menu_usuario_admin_abierto) return;
  estado.menu_usuario_admin_abierto = false;

  const menu = document.getElementById('menu_usuario_admin');
  const boton = document.getElementById('boton_menu_usuario_admin');
  if (menu) menu.classList.add('menu_usuario_admin--oculto');
  if (boton) boton.setAttribute('aria-expanded', 'false');
}

function cerrar_sesion_admin() {
  cerrar_menu_usuario_admin();
  limpiar_sesion_y_redirigir('../html/login.html');
}

/* ──────────────────────────────────────────────────────
   11. EVENTOS E INICIALIZACIÓN
   ────────────────────────────────────────────────────── */
function registrar_eventos() {
  document.querySelectorAll('.barra_lateral__item').forEach((item) => {
    item.addEventListener('click', () => cambiar_vista_admin(item.dataset.vista));
  });

  document.querySelectorAll('.nav_inferior_movil__item').forEach((item) => {
    item.addEventListener('click', () => cambiar_vista_admin(item.dataset.vista));
  });

  document.getElementById('boton_volver')?.addEventListener('click', volver_a_listado);
  document.getElementById('buscador_inmuebles')?.addEventListener('input', filtrar_inmuebles);
  document.getElementById('buscador_usuarios')?.addEventListener('input', handle_filtrar_usuarios);

  document.querySelectorAll('#vista_inmuebles .boton_filtro').forEach((btn) => {
    btn.addEventListener('click', () => aplicar_filtro_estado(btn.dataset.filtro, btn));
  });

  document.querySelectorAll('#vista_usuarios .boton_filtro').forEach((btn) => {
    btn.addEventListener('click', () => aplicar_filtro_usuarios(btn.dataset.filtroUsuario, btn));
  });

  document.getElementById('boton_menu_usuario_admin')?.addEventListener('click', alternar_menu_usuario_admin);
  document.getElementById('boton_cerrar_sesion_admin')?.addEventListener('click', cerrar_sesion_admin);

  document.getElementById('modal_usuario_cerrar')?.addEventListener('click', cerrar_modal_usuario);
  document.getElementById('modal_usuario_fondo')?.addEventListener('click', cerrar_modal_usuario);

  document.getElementById('modal_confirmacion_cerrar')?.addEventListener('click', () => cerrar_modal_confirmacion(false));
  document.getElementById('modal_confirmacion_fondo')?.addEventListener('click', () => cerrar_modal_confirmacion(false));
  document.getElementById('modal_confirmacion_cancelar')?.addEventListener('click', () => cerrar_modal_confirmacion(false));
  document.getElementById('modal_confirmacion_aceptar')?.addEventListener('click', () => cerrar_modal_confirmacion(true));

  document.getElementById('boton_nuevo_admin')?.addEventListener('click', abrir_modal_crear_admin);
  document.getElementById('modal_crear_admin_cerrar')?.addEventListener('click', cerrar_modal_crear_admin);
  document.getElementById('modal_crear_admin_fondo')?.addEventListener('click', cerrar_modal_crear_admin);
  document.getElementById('modal_crear_admin_cancelar')?.addEventListener('click', cerrar_modal_crear_admin);
  document.getElementById('formulario_crear_admin')?.addEventListener('submit', (e) => {
    void manejar_crear_admin(e);
  });

  [
    ['nuevo_admin_nombre', 'error_nuevo_admin_nombre'],
    ['nuevo_admin_correo', 'error_nuevo_admin_correo'],
    ['nuevo_admin_telefono', 'error_nuevo_admin_telefono'],
    ['nuevo_admin_contrasena', 'error_nuevo_admin_contrasena'],
    ['nuevo_admin_confirmar', 'error_nuevo_admin_confirmar'],
  ].forEach(([idCampo, idError]) => {
    document.getElementById(idCampo)?.addEventListener('input', () => {
      const campo = document.getElementById(idCampo);
      const error = document.getElementById(idError);
      const alerta = document.getElementById('alerta_crear_admin_general');
      if (campo) campo.classList.remove('campo_modal_invalido');
      if (error) {
        error.textContent = '';
        error.hidden = true;
      }
      if (alerta) {
        alerta.textContent = '';
        alerta.hidden = true;
      }
    });
  });

  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      if (resolver_confirmacion_admin) cerrar_modal_confirmacion(false);
      cerrar_modal_usuario();
      cerrar_modal_crear_admin();
    }
  });

  // Delegación global para botones dinámicos dentro del panel
  document.getElementById('pantalla_admin')?.addEventListener('click', (e) => {
    const btnVerInmueble = e.target.closest('[data-ver-inmueble]');
    if (btnVerInmueble) {
      ver_detalle(btnVerInmueble.dataset.verInmueble);
      return;
    }

    const btnEliminarInmueble = e.target.closest('[data-eliminar-inmueble]');
    if (btnEliminarInmueble) {
      void confirmar_eliminar_inmueble(btnEliminarInmueble.dataset.eliminarInmueble);
      return;
    }

    const btnEstado = e.target.closest('[data-cambiar-estado]');
    if (btnEstado) {
      void cambiar_estado_inmueble(btnEstado.dataset.cambiarEstado, btnEstado.dataset.nuevoEstado);
      return;
    }

    const btnEliminarImg = e.target.closest('[data-eliminar-imagen]');
    if (btnEliminarImg) {
      void eliminar_imagen_inmueble(btnEliminarImg.dataset.eliminarImagen);
      return;
    }

    const btnVerUsuario = e.target.closest('[data-ver-usuario]');
    if (btnVerUsuario) {
      void ver_usuario(btnVerUsuario.dataset.verUsuario);
      return;
    }

    const btnEliminarUsuario = e.target.closest('[data-eliminar-usuario]');
    if (btnEliminarUsuario && !btnEliminarUsuario.disabled) {
      void eliminar_usuario(btnEliminarUsuario.dataset.eliminarUsuario);
    }
  });

  // Accesibilidad por teclado en pendientes del tablero
  document.getElementById('lista_pendientes_tablero')?.addEventListener('keydown', (e) => {
    if (e.key === 'Enter' || e.key === ' ') {
      const item = e.target.closest('[data-ver-inmueble]');
      if (item) {
        e.preventDefault();
        ver_detalle(item.dataset.verInmueble);
      }
    }
  });

  // Cerrar menú de sesión al hacer clic fuera
  document.addEventListener('click', (e) => {
    const menu = document.getElementById('menu_usuario_admin');
    const boton = document.getElementById('boton_menu_usuario_admin');
    if (estado.menu_usuario_admin_abierto && menu && boton) {
      if (!menu.contains(e.target) && !boton.contains(e.target)) {
        cerrar_menu_usuario_admin();
      }
    }
  });
}

function inicializar() {
  const usuario = verificar_acceso_admin();
  if (!usuario) return;

  registrar_eventos();
  cambiar_vista_admin('tablero');
  void cargar_datos_panel();
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', inicializar);
} else {
  inicializar();
}
