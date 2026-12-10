/* ═══════════════════════════════════════════════════════════════
   REVER INMOBILIARIA — JavaScript Principal
   Nomenclatura: Español + snake_case
═══════════════════════════════════════════════════════════════ */

'use strict';

/* ── Constantes ── */
const RETRASO_ANIMACION   = 1500;
const TIEMPO_NOTIFICACION = 3000;

const IMAGEN_PLACEHOLDER_SVG =
  'data:image/svg+xml;utf8,' +
  encodeURIComponent(
    '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 400 260">' +
      '<rect width="400" height="260" fill="#1A1A1A"/>' +
      '<path d="M90 190V115L200 45L310 115V190H235V140H165V190H90Z" fill="#C5A365" fill-opacity="0.85"/>' +
      '<text x="200" y="228" text-anchor="middle" font-family="Arial,sans-serif" font-size="16" font-weight="700" fill="#FFFFFF">REVER INMOBILIARIA</text>' +
    '</svg>'
  );

const COORDENADAS_CIUDADES = {
  bogota: [4.653332, -74.083652],
  medellin: [6.244203, -75.581212],
  cali: [3.451647, -76.531985],
  barranquilla: [10.96854, -74.78132],
  cartagena: [10.391049, -75.479426],
  bucaramanga: [7.119349, -73.122742],
  pereira: [4.808717, -75.690601],
  manizales: [5.06889, -75.51738],
  armenia: [4.533889, -75.681111],
  'santa marta': [11.24079, -74.19904],
  villavicencio: [4.142, -73.62664],
  cucuta: [7.89391, -72.50782],
  ibague: [4.43889, -75.23222],
};

const COORDENADAS_LOCALIDADES = {
  usaquen: [4.7042, -74.0315],
  chapinero: [4.6458, -74.0631],
  'santa fe': [4.6097, -74.0702],
  san_cristobal: [4.5686, -74.0884],
  'san cristobal': [4.5686, -74.0884],
  usme: [4.4806, -74.1268],
  tunjuelito: [4.5736, -74.1322],
  bosa: [4.6156, -74.1872],
  kennedy: [4.6295, -74.1489],
  fontibon: [4.6776, -74.1426],
  engativa: [4.7073, -74.1131],
  suba: [4.741, -74.084],
  'barrios unidos': [4.6685, -74.0751],
  teusaquillo: [4.6406, -74.0772],
  'los martires': [4.6073, -74.0885],
  'antonio narino': [4.5881, -74.1014],
  'puente aranda': [4.6164, -74.1149],
  'la candelaria': [4.5964, -74.0729],
  'rafael uribe uribe': [4.5665, -74.1128],
  'ciudad bolivar': [4.5579, -74.1541],
  poblado: [6.2088, -75.5662],
  'el poblado': [6.2088, -75.5662],
  laureles: [6.245, -75.5957],
  envigado: [6.1759, -75.5917],
  belen: [6.2314, -75.6033],
  sabaneta: [6.1515, -75.6166],
  robledo: [6.2775, -75.5947],
  ciudad_jardin: [3.3627, -76.5333],
  'ciudad jardin': [3.3627, -76.5333],
  pance: [3.3323, -76.5382],
  granada: [3.4573, -76.5364],
  'el penon': [3.4494, -76.5446],
  'alto prado': [10.9977, -74.8058],
  riomar: [11.0124, -74.8229],
  bocagrande: [10.4055, -75.5535],
  castillogrande: [10.3982, -75.5529],
};

/* ── Estado global de la aplicación ── */
const estado = {
  sesion_activa: false,
  nombre_usuario: null,
  email_usuario:  null,
  imagen_usuario: null,
  modo_navegacion: 'todos',
  solo_favoritos: false,
  sidebar_abierto: typeof window !== 'undefined' ? window.innerWidth >= 1024 : true,
  mapa_ampliado: false,
  menu_usuario_abierto: false,
  filtrar_por_area_mapa: false,
  catalogo_localidades: [],
  filtros: {
    tipos:    new Set(),
    precio_max: null,
    area_max: null,
    habitaciones: null,
    habitaciones_es_minimo: false,
    banos:    null,
    banos_es_minimo: false,
    pisos:    null,          
    pisos_es_minimo: false,    
    ciudad: null,
    localidad: null,
    estacionamientos: false,
    mascotas: false,
    caracteristicas: new Set(),
  },
  propiedades: [],
};

/* ── Base de datos de propiedades ── */
const API_URL = window.location.port === '5500' ? 'https://localhost:7015/api' : '/api'; 

function resolver_coordenadas_propiedad(item) {
  const lat = Number.parseFloat(item.latitud);
  const lng = Number.parseFloat(item.longitud);

  if (
    Number.isFinite(lat) &&
    Number.isFinite(lng) &&
    (Math.abs(lat) > 0.0001 || Math.abs(lng) > 0.0001) &&
    Math.abs(lat) <= 90 &&
    Math.abs(lng) <= 180
  ) {
    return { latitud: lat, longitud: lng, exacta: true };
  }

  const clave_localidad = normalizar_texto(item.localidad);
  const clave_ciudad = normalizar_texto(item.ciudad);

  let base = null;
  if (clave_localidad && COORDENADAS_LOCALIDADES[clave_localidad]) {
    base = COORDENADAS_LOCALIDADES[clave_localidad];
  } else if (clave_ciudad) {
    const clave_encontrada = Object.keys(COORDENADAS_CIUDADES).find(c => clave_ciudad.includes(c));
    if (clave_encontrada) base = COORDENADAS_CIUDADES[clave_encontrada];
  }
  if (!base) base = COORDENADAS_CIUDADES.bogota;

  // Desplazamiento determinístico en espiral áurea para inmuebles históricos sin pin GPS
  const id = Number(item.idInmueble) || 1;
  const angulo = id * 2.39996323;
  const radio = 0.0018 + ((id % 9) * 0.00065);

  return {
    latitud: Number((base[0] + Math.sin(angulo) * radio).toFixed(6)),
    longitud: Number((base[1] + Math.cos(angulo) * radio).toFixed(6)),
    exacta: false,
  };
}

async function cargar_propiedades() {
  mostrar_esqueleto_propiedades(); 

  try {
    const token = localStorage.getItem('token');
    const respuesta = await fetch(`${API_URL}/inmueble`, {
      headers: token ? { Authorization: `Bearer ${token}` } : {}
    });
    if (!respuesta.ok) throw new Error('No se pudieron cargar las propiedades');

    const datos = await respuesta.json();

    estado.propiedades = datos.map(item => {
      const caracts = item.caracteristicas || [];
      const coords = resolver_coordenadas_propiedad(item);
      return {
        id: item.idInmueble,
        titulo: item.titulo,
        precio_etiqueta: `$${item.precio ? item.precio.toLocaleString('es-CO') : 0}`,
        precio: item.precio,
        ubicacion: item.ubicacion,
        direccion: item.direccion || '',
        latitud: coords.latitud,
        longitud: coords.longitud,
        coordenada_exacta: coords.exacta,
        hab: item.habitaciones,
        banos: item.banos,
        pisos: item.pisos,
        parqueaderos: item.parqueaderos ?? item.estacionamientos ?? 0,
        area: item.metrosCuadrados,
        imagen: item.imagenUrl,
        badge: null,
        modo: item.modo === 'venta' ? 'compra' : 'arriendo',
        tipo: item.tipo,
        ciudad: item.ciudad,
        localidad: item.localidad,
        caracteristicas: caracts,
        es_favorito: Boolean(item.esFavorito),
      };
    });

    renderizar_propiedades({ ajustar_mapa: true });
  } catch (error) {
    console.error(error);
    mostrar_notificacion('No se pudieron cargar las propiedades', 'error');
    actualizar_resumen_area_mapa();
  }
}

async function cargar_filtro_tipo_inmueble() {
  const contenedor = obtener_elemento('lista_checkboxes_tipos');
  if (!contenedor) return;

  try {
    const tipos = await fetch(`${API_URL}/TipoInmueble`).then(r => r.json());

    contenedor.innerHTML = tipos.map(t => `
      <label class="etiqueta_checkbox">
        <input 
          type="checkbox" 
          class="checkbox_tipo" 
          value="${t.nombre}" 
          onchange="manejar_checkbox_tipo(this, '${t.nombre}')" 
        />
        <span class="caja_checkbox" aria-hidden="true"></span>
        ${t.nombre}
      </label>
    `).join('');
  } catch (error) {
    console.error('Error al cargar tipos de inmueble:', error);
  }
}

async function cargar_filtro_ubicacion() {
  const select_ciudad = obtener_elemento('filtro_ciudad');
  if (!select_ciudad) return;

  try {
    const [ciudades, localidades] = await Promise.all([
      fetch(`${API_URL}/Ciudad`).then(r => r.json()),
      fetch(`${API_URL}/Localidad`).then(r => r.json()),
    ]);

    estado.catalogo_localidades = localidades;

    ciudades.forEach(c => select_ciudad.add(new Option(c.nombre, c.idCiudad)));
  } catch (error) {
    console.error('Error cargando ubicación:', error);
  }
}

function manejar_cambio_filtro_ciudad() {
  const select_ciudad = obtener_elemento('filtro_ciudad');
  const contenedor_localidad = obtener_elemento('contenedor_filtro_localidad');
  const select_localidad = obtener_elemento('filtro_localidad');
  
  if (!select_ciudad) return;

  const idCiudad = Number.parseInt(select_ciudad.value, 10);
  const nombre_ciudad = select_ciudad.value ? select_ciudad.options[select_ciudad.selectedIndex].text : null;

  estado.filtros.ciudad = nombre_ciudad;
  estado.filtros.localidad = null;

  select_localidad.innerHTML = '<option value="">Todas las localidades</option>';

  if (!select_ciudad.value) {
    contenedor_localidad.classList.add('oculto');
    actualizar_estado_botones_filtros();
    renderizar_propiedades();
    return;
  }

  // Filtrar localidades que pertenecen a la ciudad seleccionada
  const localidades_de_la_ciudad = estado.catalogo_localidades.filter(l => l.idCiudad === idCiudad);

  if (localidades_de_la_ciudad.length > 0) {
    contenedor_localidad.classList.remove('oculto');
    localidades_de_la_ciudad.forEach(loc => {
      select_localidad.add(new Option(loc.nombre, loc.idLocalidad));
    });
  } else {
    contenedor_localidad.classList.add('oculto');
  }

  actualizar_estado_botones_filtros();
  renderizar_propiedades();
}

function manejar_cambio_filtro_localidad() {
  const select_localidad = obtener_elemento('filtro_localidad');

  estado.filtros.localidad = select_localidad.value ? select_localidad.options[select_localidad.selectedIndex].text : null;

  actualizar_estado_botones_filtros();
  renderizar_propiedades();
}

async function cargar_caracteristicas_filtro() {
  const contenedor = obtener_elemento('lista_checkboxes_caracteristicas');
  if (!contenedor) return;

  try {
    const caracteristicas = await fetch(`${API_URL}/Caracteristica`).then(r => r.json());

    contenedor.innerHTML = caracteristicas.map(c => `
      <label class="etiqueta_checkbox">
        <input type="checkbox" class="checkbox_caracteristica" value="${c.nombre}" onchange="manejar_checkbox_caracteristica(this, '${c.nombre}')" />
        <span class="caja_checkbox" aria-hidden="true"></span>
        ${c.nombre}
      </label>
    `).join('');
  } catch (error) {
    console.error('Error al cargar características:', error);
  }
}

/* ── Menú desplegable de características ── */

function alternar_desplegable_caracteristicas() {
  const boton = obtener_elemento('boton_desplegable_caracteristicas');
  const panel = obtener_elemento('panel_caracteristicas');
  if (!boton || !panel) return;

  const abrir = panel.hidden;
  panel.hidden = !abrir;
  boton.setAttribute('aria-expanded', abrir);
  boton.classList.toggle('abierto', abrir);

  if (abrir) {
    const buscador = obtener_elemento('buscador_caracteristicas');
    if (buscador) buscador.focus();
  }
}

function actualizar_contador_caracteristicas() {
  const contador = obtener_elemento('contador_caracteristicas');
  if (!contador) return;

  const total = estado.filtros.caracteristicas.size;
  contador.textContent = total;
  contador.hidden = total === 0;
}

function normalizar_texto(texto) {
  return (texto || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim();
}

function filtrar_lista_caracteristicas(texto) {
  const consulta = normalizar_texto(texto);
  const etiquetas = document.querySelectorAll('#lista_checkboxes_caracteristicas .etiqueta_checkbox');
  let visibles = 0;

  etiquetas.forEach(etiqueta => {
    const coincide = normalizar_texto(etiqueta.textContent).includes(consulta);
    etiqueta.style.display = coincide ? '' : 'none';
    if (coincide) visibles++;
  });

  const aviso = obtener_elemento('sin_resultados_caracteristicas');
  if (aviso) aviso.hidden = visibles > 0 || etiquetas.length === 0;
}

function manejar_checkbox_caracteristica(checkbox, nombre) {
  if (checkbox.checked) {
    estado.filtros.caracteristicas.add(nombre);
  } else {
    estado.filtros.caracteristicas.delete(nombre);
  }
  actualizar_estado_botones_filtros();
  renderizar_propiedades();
}

/**
 * Decodifica el payload de un JWT.
 */
function decodificar_token(token) {
  try {
    const payload = token.split('.')[1];
    const decodificado = atob(payload.replace(/-/g, '+').replace(/_/g, '/'));
    return JSON.parse(decodificado);
  } catch {
    return null;
  }
}

/**
 * Obtiene los datos del usuario en sesión desde el JWT.
 */
function obtener_usuario_actual() {
  const token = localStorage.getItem('token');
  if (!token) return null;

  const payload = decodificar_token(token);
  if (!payload) return null;

  return {
    idUsuario: Number.parseInt(payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'], 10),
    correo: payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'],
    idRol: Number.parseInt(payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'], 10),
    nombre: payload['nombre'],
  };
}

/* ════════════════════════════════════════════════════════════
   UTILIDADES
════════════════════════════════════════════════════════════ */

function obtener_elemento(id) {
  return document.getElementById(id);
}

function escapar_html(valor) {
  return String(valor ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function formatear_precio_corto_mapa(valor) {
  const numero = Number(valor) || 0;
  if (numero >= 1000000000) {
    const miles = numero / 1000000000;
    return `$${Number.isInteger(miles) ? miles : miles.toFixed(1).replace('.', ',')}MM`;
  }
  if (numero >= 1000000) {
    const millones = numero / 1000000;
    const texto = millones >= 10 || Number.isInteger(millones)
      ? Math.round(millones)
      : millones.toFixed(1).replace('.', ',');
    return `$${texto}M`;
  }
  if (numero >= 1000) {
    return `$${Math.round(numero / 1000)}K`;
  }
  return `$${numero.toLocaleString('es-CO')}`;
}

function formatear_precio(valor) {
  if (valor >= 100) return '$1.000M+';
  const precio = Math.round(100 + valor * 9);
  if (precio >= 1000) return '$' + (precio / 1000).toFixed(precio % 1000 === 0 ? 0 : 1) + 'B';
  return '$' + precio + 'M';
}

function toggle_carga_boton(boton, cargando, texto_normal) {
  if (cargando) {
    boton.disabled = true;
    boton.innerHTML = '<span style="display:flex;align-items:center;gap:.5rem;justify-content:center">' +
      '<svg width="16" height="16" viewBox="0 0 16 16" fill="none" style="animation:girar_carga .8s linear infinite">' +
      '<circle cx="8" cy="8" r="6" stroke="rgba(255,255,255,.3)" stroke-width="2"/>' +
      '<path d="M14 8a6 6 0 0 0-6-6" stroke="white" stroke-width="2" stroke-linecap="round"/></svg>' +
      texto_normal + '...</span>';
  } else {
    boton.disabled = false;
    boton.textContent = texto_normal;
  }
}

function mostrar_notificacion(mensaje, tipo) {
  const contenedor = obtener_elemento('contenedor_notificaciones');
  if (!contenedor) return;

  const notif = document.createElement('div');
  notif.setAttribute('role', 'alert');
  notif.setAttribute('aria-live', 'polite');

  const colores = {
    exito: 'background:#10B981;color:#fff',
    error: 'background:#EF4444;color:#fff',
    info:  'background:#3B82F6;color:#fff',
  };

  notif.setAttribute('style',
    'padding:.75rem 1.25rem;border-radius:.5rem;font-size:.875rem;font-weight:600;' +
    'box-shadow:0 4px 12px rgba(0,0,0,.15);' + (colores[tipo] || colores.info) +
    ';animation:aparecer_notif .3s ease;max-width:20rem;'
  );
  notif.textContent = mensaje;
  contenedor.appendChild(notif);

  setTimeout(() => {
    notif.style.animation = 'desaparecer_notif .3s ease forwards';
    setTimeout(() => notif.remove(), 300);
  }, TIEMPO_NOTIFICACION);
}

function animar_sacudir(elemento) {
  elemento.classList.add('animacion_sacudir');
  elemento.addEventListener('animationend', () => {
    elemento.classList.remove('animacion_sacudir');
  }, { once: true });
}

/* ════════════════════════════════════════════════════════════
   NAVEGACIÓN Y MODO
════════════════════════════════════════════════════════════ */

function cambiar_modo_navegacion(modo) {
  estado.modo_navegacion = modo === '' ? 'todos' : modo;
  estado.solo_favoritos = false;

  document.querySelectorAll('[data-modo]').forEach(boton => {
    const modo_boton = boton.dataset.modo;
    boton.classList.toggle('activo', modo_boton === modo);
  });

  const titulo = obtener_elemento('titulo_seccion');
  const desc   = obtener_elemento('descripcion_seccion');
  if (titulo) {
    const titulos = {
      todos:    'Descubre tu próximo hogar',
      arriendo: 'Propiedades en arriendo',
      compra:   'Propiedades en compra',
    };
    titulo.textContent = titulos[estado.modo_navegacion] ?? titulos.todos;
  }
  if (desc) {
    const descs = {
      todos:    'Explora todas las propiedades disponibles',
      arriendo: 'Encuentra el arriendo perfecto para ti',
      compra:   'Invierte en tu propiedad ideal',
    };
    desc.textContent = descs[estado.modo_navegacion] ?? descs.todos;
  }

  if (modo === '') {
    limpiar_filtros();
  }

  cerrar_menu_movil();
  renderizar_propiedades();
}

function alternar_menu_movil() {
  const menu = obtener_elemento('menu_movil');
  if (!menu) return;
  const visible = !menu.classList.contains('oculto');
  menu.classList.toggle('oculto', visible);
}

function cerrar_menu_movil() {
  const menu = obtener_elemento('menu_movil');
  if (menu) menu.classList.add('oculto');
}

function mostrar_favoritos() {
  const usuario = obtener_usuario_actual();
  if (!usuario) {
    mostrar_notificacion('Inicia sesión como comprador para ver tus favoritos.', 'info');
    return;
  }

  if (usuario.idRol === 2) {
    mostrar_notificacion('La lista de favoritos está disponible para compradores.', 'info');
    return;
  }

  estado.solo_favoritos = !estado.solo_favoritos;
  const titulo = obtener_elemento('titulo_seccion');
  const desc = obtener_elemento('descripcion_seccion');
  if (titulo) {
    titulo.textContent = estado.solo_favoritos ? 'Mis propiedades favoritas' : 'Descubre tu próximo hogar';
  }
  if (desc) {
    desc.textContent = estado.solo_favoritos
      ? 'Inmuebles que guardaste para revisar luego'
      : 'Explora todas las propiedades disponibles';
  }

  renderizar_propiedades({ ajustar_mapa: true });
}

function es_vista_movil() {
  return window.innerWidth < 1024;
}

function actualizar_bloqueo_scroll_movil() {
  const bloquear = es_vista_movil() && (estado.sidebar_abierto || estado.mapa_ampliado);
  document.body.classList.toggle('sin_scroll_movil', bloquear);
}

function mostrar_mapa() {
  if (es_vista_movil()) {
    abrir_mapa_ampliado();
    setTimeout(() => ajustar_vista_mapa_propiedades(), 100);
    return;
  }
  ajustar_vista_mapa_propiedades();
}

function alternar_menu_usuario() {
  estado.menu_usuario_abierto = !estado.menu_usuario_abierto;
  
  const menu = obtener_elemento('menu_usuario');
  const boton = obtener_elemento('boton_menu_usuario') || document.querySelector('.boton_avatar_usuario');
  
  if (menu) {
    menu.classList.toggle('menu_usuario--oculto', !estado.menu_usuario_abierto);
    menu.style.display = estado.menu_usuario_abierto ? 'block' : '';
  }
  
  if (boton) {
    boton.setAttribute('aria-expanded', estado.menu_usuario_abierto);
  }
}

function cerrar_menu_usuario() {
  if (estado.menu_usuario_abierto) {
    estado.menu_usuario_abierto = false;
    
    const menu = obtener_elemento('menu_usuario');
    const boton = obtener_elemento('boton_menu_usuario') || document.querySelector('.boton_avatar_usuario');
    
    if (menu) {
      menu.classList.add('menu_usuario--oculto');
      menu.style.display = '';
    }
    
    if (boton) {
      boton.setAttribute('aria-expanded', 'false');
    }
  }
}

function verificar_autenticacion() {
  const usuario = obtener_usuario_actual();
  estado.sesion_activa = !!usuario;

  if (usuario) {
    estado.nombre_usuario = usuario.nombre;
    estado.email_usuario = usuario.correo;
    mostrar_opciones_autenticado();
    void cargar_avatar_usuario_nav(usuario.idUsuario);
  } else {
    mostrar_opciones_no_autenticado();
  }
}

async function cargar_avatar_usuario_nav(idUsuario) {
  const avatarImg = obtener_elemento('avatar_imagen');
  if (!avatarImg || !idUsuario) return;

  const cacheUrl = localStorage.getItem('foto_perfil_url');
  if (cacheUrl) {
    avatarImg.src = cacheUrl;
    avatarImg.onerror = () => { avatarImg.src = '../assets/iconos/usuario.svg'; };
    return;
  }

  const token = localStorage.getItem('token');
  if (!token) return;

  try {
    const resp = await fetch(`${API_URL}/Usuario/${idUsuario}`, {
      headers: { Authorization: `Bearer ${token}` }
    });
    if (!resp.ok) return;
    const usuario = await resp.json();
    if (usuario.fotoPerfilUrl) {
      localStorage.setItem('foto_perfil_url', usuario.fotoPerfilUrl);
      avatarImg.src = usuario.fotoPerfilUrl;
      avatarImg.onerror = () => { avatarImg.src = '../assets/iconos/usuario.svg'; };
    }
  } catch {
    // Mantener icono por defecto si falla la consulta de avatar
  }
}

function mostrar_opciones_autenticado() {
  const opcionesAuth = obtener_elemento('opciones_autenticado');
  const opcionesNoAuth = obtener_elemento('opciones_no_autenticado');
  const textoAcceso = obtener_elemento('texto_acceso_usuario');
  const botonAvatar = obtener_elemento('boton_menu_usuario') || document.querySelector('.boton_avatar_usuario');

  if (opcionesAuth) opcionesAuth.classList.remove('oculto');
  if (opcionesNoAuth) opcionesNoAuth.classList.add('oculto');
  if (textoAcceso) textoAcceso.classList.add('oculto');
  if (botonAvatar) botonAvatar.classList.remove('boton_avatar_usuario--invitado');
}

function mostrar_opciones_no_autenticado() {
  const opcionesAuth = obtener_elemento('opciones_autenticado');
  const opcionesNoAuth = obtener_elemento('opciones_no_autenticado');
  const textoAcceso = obtener_elemento('texto_acceso_usuario');
  const botonAvatar = obtener_elemento('boton_menu_usuario') || document.querySelector('.boton_avatar_usuario');

  if (opcionesAuth) opcionesAuth.classList.add('oculto');
  if (opcionesNoAuth) opcionesNoAuth.classList.remove('oculto');
  if (textoAcceso) textoAcceso.classList.remove('oculto');
  if (botonAvatar) botonAvatar.classList.add('boton_avatar_usuario--invitado');
}

function ir_a_perfil() {
  cerrar_menu_usuario();
  window.location.href = 'perfil.html';
}

function ir_a_favoritos() {
  cerrar_menu_usuario();
  if (!estado.solo_favoritos) {
    mostrar_favoritos();
  } else {
    renderizar_propiedades({ ajustar_mapa: true });
  }
}

function ir_a_publicaciones() {
    const usuario = obtener_usuario_actual();
    
    // Bloqueo de seguridad por si intentan forzar la función desde la consola
    if (!usuario || usuario.idRol !== 2) {
        return; 
    }

    cerrar_menu_usuario();
    window.location.href = 'mis_inmuebles.html';
}

function verificar_permisos_menu() {
    const usuario = obtener_usuario_actual();
    const btnMisInmuebles = document.getElementById('btn_mis_inmuebles');

    // Si el botón no existe en el HTML actual, evitamos errores
    if (!btnMisInmuebles) return;

    if (usuario && usuario.idRol === 2) {
        // Si es rol 2, nos aseguramos de que sea visible
        btnMisInmuebles.style.display = 'flex'; // Usamos flex para mantener el diseño de tus botones
    } else {
        // Si es cualquier otro rol (o no está logueado), se destruye visualmente del menú
        btnMisInmuebles.style.display = 'none';
    }
}

// Ejecutar automáticamente cuando cargue el script/página
document.addEventListener('DOMContentLoaded', verificar_permisos_menu);


function ir_a_login() {
  cerrar_menu_usuario();
  window.location.href = 'login.html';
}

function ir_a_registro() {
  cerrar_menu_usuario();
  window.location.href = 'registro.html';
}

function cerrar_sesion() {
  localStorage.removeItem('sesion_activa');
  localStorage.removeItem('token');
  localStorage.removeItem('usuario_actual');
  localStorage.removeItem('foto_perfil_url');

  const avatarImg = obtener_elemento('avatar_imagen');
  if (avatarImg) avatarImg.src = '../assets/iconos/usuario.svg';

  estado.sesion_activa = false;
  estado.nombre_usuario = null;
  estado.email_usuario = null;
  
  // Solo llamar funciones de UI si estamos en la página principal
  if (typeof mostrar_opciones_no_autenticado === 'function') {
    mostrar_opciones_no_autenticado();
  }
  if (typeof cerrar_menu_usuario === 'function') {
    cerrar_menu_usuario();
  }
  if (typeof mostrar_notificacion === 'function') {
    mostrar_notificacion('Sesión cerrada correctamente', 'exito');
  }
 
  // Redirigir a login después de cerrar sesión
  setTimeout(() => {
    window.location.href = 'login.html';
  }, 1000);
}

/* ════════════════════════════════════════════════════════════
   FILTROS
════════════════════════════════════════════════════════════ */

function sincronizar_ui_filtros() {
  const sidebar = obtener_elemento('barra_filtros');
  const backdrop = obtener_elemento('backdrop_filtros');
  const boton_reabrir = obtener_elemento('boton_reabrir_filtros');
  const boton_flotante = obtener_elemento('boton_toggle_filtros_flotante');
  const movil = es_vista_movil();

  if (sidebar) sidebar.classList.toggle('colapsada', !estado.sidebar_abierto);
  if (backdrop) backdrop.classList.toggle('oculto', !(movil && estado.sidebar_abierto));

  if (boton_reabrir) {
    const mostrar_reabrir = !estado.sidebar_abierto || movil;
    boton_reabrir.classList.toggle('visible', mostrar_reabrir);
    boton_reabrir.classList.toggle('oculto', !mostrar_reabrir);
    boton_reabrir.setAttribute('aria-expanded', String(estado.sidebar_abierto));
  }

  if (boton_flotante) {
    boton_flotante.setAttribute('aria-expanded', String(estado.sidebar_abierto));
  }

  actualizar_bloqueo_scroll_movil();
  programar_posicion_mapa();
  setTimeout(() => {
    if (mapa_leaflet) mapa_leaflet.invalidateSize();
  }, 280);
}

function alternar_panel_filtros() {
  estado.sidebar_abierto = !estado.sidebar_abierto;
  if (estado.sidebar_abierto) {
    cerrar_menu_usuario();
  }
  sincronizar_ui_filtros();
}

function cerrar_panel_filtros() {
  estado.sidebar_abierto = false;
  sincronizar_ui_filtros();
}

function actualizar_estado_botones_filtros() {
  actualizar_contador_caracteristicas();

  const total_filtros_activos =
    estado.filtros.tipos.size +
    (estado.filtros.precio_max !== null ? 1 : 0) +
    (estado.filtros.area_max !== null ? 1 : 0) +
    (estado.filtros.habitaciones !== null ? 1 : 0) +
    (estado.filtros.banos !== null ? 1 : 0) +
    (estado.filtros.pisos !== null ? 1 : 0) +
    (estado.filtros.ciudad !== null ? 1 : 0) +
    (estado.filtros.localidad !== null ? 1 : 0) +
    (estado.filtros.estacionamientos ? 1 : 0) +
    (estado.filtros.mascotas ? 1 : 0) +
    estado.filtros.caracteristicas.size +
    (estado.filtrar_por_area_mapa ? 1 : 0);

  const contador_filtros = obtener_elemento('contador_filtros_activos');
  if (contador_filtros) {
    contador_filtros.textContent = total_filtros_activos;
    contador_filtros.hidden = total_filtros_activos === 0;
  }

  const boton_limpiar = obtener_elemento('boton_limpiar');
  if (!boton_limpiar) return;

  boton_limpiar.classList.toggle('oculto', total_filtros_activos === 0);
}

function manejar_checkbox_tipo(checkbox, tipo) {
  if (checkbox.checked) {
    estado.filtros.tipos.add(tipo);
  } else {
    estado.filtros.tipos.delete(tipo);
  }
  actualizar_estado_botones_filtros();
  renderizar_propiedades();
}

function actualizar_precio(deslizador) {
  const valor = Number.parseInt(deslizador.value, 10);
  estado.filtros.precio_max = valor;

  const etiqueta = obtener_elemento('valor_precio_actual');
  if (etiqueta) etiqueta.textContent = formatear_precio(valor);

  const relleno = obtener_elemento('relleno_deslizador');
  if (relleno) relleno.style.width = valor + '%';

  actualizar_estado_botones_filtros();
  renderizar_propiedades();
}

function actualizar_filtro_area(valor) {
  const numValor = Number.parseFloat(valor);
  estado.filtros.area_max = Number.isNaN(numValor) ? null : numValor;

  const textoArea = obtener_elemento('valor_area_texto');
  if (textoArea) {
    textoArea.textContent = `Hasta ${Number(numValor).toLocaleString('es-CO')} m²`;
  }

  const inputRango = obtener_elemento('filtro_area');
  if (inputRango) {
    const min = Number.parseFloat(inputRango.min) || 10;
    const max = Number.parseFloat(inputRango.max) || 600;
    const porcentaje = ((numValor - min) / (max - min)) * 100;
    inputRango.style.setProperty('--progreso', `${porcentaje}%`);
  }

  actualizar_estado_botones_filtros();
  renderizar_propiedades();
}

function seleccionar_pastilla(pastilla_elemento) {
  const grupo = pastilla_elemento.dataset.grupo;
  const valor = pastilla_elemento.dataset.valor;
  const ya_activa = pastilla_elemento.classList.contains('activa');

  const grupo_pastillas = pastilla_elemento.closest('.grupo_pastillas');
  if (grupo_pastillas) {
    grupo_pastillas.querySelectorAll('.pastilla').forEach(p => p.classList.remove('activa'));
  }

  if (ya_activa) {
    estado.filtros[grupo] = null;
    estado.filtros[`${grupo}_es_minimo`] = false;
  } else {
    pastilla_elemento.classList.add('activa');
    const es_minimo = valor.includes('+');
    estado.filtros[grupo] = Number.parseInt(valor.replace('+', ''), 10);
    estado.filtros[`${grupo}_es_minimo`] = es_minimo;
  }

  actualizar_estado_botones_filtros();
  renderizar_propiedades();
}

function alternar_estacionamiento(checkbox) {
  estado.filtros.estacionamientos = checkbox.checked;
  actualizar_estado_botones_filtros();
  renderizar_propiedades();
}

function alternar_mascotas(checkbox) {
  estado.filtros.mascotas = checkbox.checked;
  actualizar_estado_botones_filtros();
  renderizar_propiedades();
}

function limpiar_filtros() {
  estado.filtros.tipos.clear();
  estado.filtros.precio_max = null;
  estado.filtros.area_max = null;
  estado.filtros.habitaciones = null;
  estado.filtros.habitaciones_es_minimo = false;
  estado.filtros.banos = null;
  estado.filtros.banos_es_minimo = false;
  estado.filtros.pisos = null;
  estado.filtros.pisos_es_minimo = false;
  estado.filtros.ciudad = null;
  estado.filtros.localidad = null;
  estado.filtros.estacionamientos = false;
  estado.filtros.mascotas = false;
  estado.filtros.caracteristicas.clear();

  const select_ciudad = obtener_elemento('filtro_ciudad');
  const contenedor_localidad = obtener_elemento('contenedor_filtro_localidad');
  const select_localidad = obtener_elemento('filtro_localidad');

  if (select_ciudad) select_ciudad.value = '';
  if (contenedor_localidad) contenedor_localidad.classList.add('oculto');
  if (select_localidad) select_localidad.innerHTML = '<option value="">Todas las localidades</option>';

  const inputArea = obtener_elemento('filtro_area');
  if (inputArea) {
    inputArea.value = inputArea.max || 600;
    const textoArea = obtener_elemento('valor_area_texto');
    if (textoArea) textoArea.textContent = `Hasta ${Number(inputArea.value).toLocaleString('es-CO')} m²`;
    inputArea.style.setProperty('--progreso', '100%');
  }

  document.querySelectorAll('.checkbox_tipo').forEach(cb => cb.checked = false);
  document.querySelectorAll('.checkbox_caracteristica').forEach(cb => cb.checked = false);
  document.querySelectorAll('.pastilla').forEach(p => p.classList.remove('activa'));

  estado.filtrar_por_area_mapa = false;
  actualizar_boton_filtro_area_mapa();

  actualizar_estado_botones_filtros();
  renderizar_propiedades({ ajustar_mapa: true });
}

/* ════════════════════════════════════════════════════════════
   RENDERIZADO DE PROPIEDADES
════════════════════════════════════════════════════════════ */

function obtener_propiedades_filtradas_base() {
  return estado.propiedades.filter(prop => {
    if (estado.solo_favoritos && !prop.es_favorito) return false;

    /* Filtro de modo */
    if (estado.modo_navegacion !== 'todos' && prop.modo !== estado.modo_navegacion) return false;

    /* Filtro de tipo */
    if (estado.filtros.tipos.size > 0 && !estado.filtros.tipos.has(prop.tipo)) return false;

    /* Filtro de precio */
    if (estado.filtros.precio_max !== null && prop.precio > estado.filtros.precio_max) return false;

    /* Filtro de área */
    if (estado.filtros.area_max !== null && prop.area > estado.filtros.area_max) return false;

    /* Filtro habitaciones */
    if (estado.filtros.habitaciones !== null) {
      const cumple = estado.filtros.habitaciones_es_minimo
        ? prop.hab >= estado.filtros.habitaciones
        : prop.hab === estado.filtros.habitaciones;
      if (!cumple) return false;
    }

    /* Filtro baños */
    if (estado.filtros.banos !== null) {
      const cumple = estado.filtros.banos_es_minimo
        ? prop.banos >= estado.filtros.banos
        : prop.banos === estado.filtros.banos;
      if (!cumple) return false;
    }

    /* Filtro pisos */
    if (estado.filtros.pisos !== null) {
      const cumple = estado.filtros.pisos_es_minimo
        ? prop.pisos >= estado.filtros.pisos
        : prop.pisos === estado.filtros.pisos;
      if (!cumple) return false;
    }

    /* Filtro ciudad y localidad */
    if (estado.filtros.ciudad && prop.ciudad !== estado.filtros.ciudad) return false;
    if (estado.filtros.localidad && prop.localidad !== estado.filtros.localidad) return false;

    /* Filtro parqueadero / estacionamiento */
    if (estado.filtros.estacionamientos && (!prop.parqueaderos || prop.parqueaderos <= 0)) return false;

    /* Filtro mascotas */
    if (estado.filtros.mascotas && !prop.mascotas) return false;

    /* Filtro características */
    if (estado.filtros.caracteristicas.size > 0) {
      const tiene_todas = Array.from(estado.filtros.caracteristicas)
        .every(c => (prop.caracteristicas || []).includes(c));
      if (!tiene_todas) return false;
    }

    return true;
  });
}

function obtener_propiedades_filtradas() {
  const base = obtener_propiedades_filtradas_base();
  if (!estado.filtrar_por_area_mapa || !mapa_leaflet) {
    return base;
  }

  const limites = mapa_leaflet.getBounds();
  return base.filter(prop =>
    Number.isFinite(prop.latitud) &&
    Number.isFinite(prop.longitud) &&
    limites.contains([prop.latitud, prop.longitud])
  );
}

function crear_html_tarjeta(prop) {
  const especificaciones = [];
  if (prop.hab > 0)          especificaciones.push(`${prop.hab} hab`);
  if (prop.banos > 0)        especificaciones.push(`${prop.banos} baños`);
  if (prop.pisos > 0) especificaciones.push(`${prop.pisos} pisos`);
  if (prop.area > 0)         especificaciones.push(`${prop.area}m²`);

  const espec_html = especificaciones
    .map((e, i) => i < especificaciones.length - 1
      ? `${e} <span class="separador_spec">·</span>`
      : e)
    .join(' ');

  const icono_mascota = prop.mascotas
    ? '<span class="icono_pet" title="Mascotas permitidas">🐾</span>'
    : '';

  const titulo_seguro = escapar_html(prop.titulo);
  const ubicacion_segura = escapar_html(prop.ubicacion || `${prop.ciudad ?? ''} ${prop.localidad ?? ''}`);
  const modo_etiqueta = prop.modo ? prop.modo.charAt(0).toUpperCase() + prop.modo.slice(1) : '';

  return `
    <article class="tarjeta_propiedad" tabindex="0" aria-label="${titulo_seguro}" onclick="navegar_a_detalle(${prop.id})">
      <div class="contenedor_imagen_propiedad">
        <img
          src="${escapar_html(prop.imagen || IMAGEN_PLACEHOLDER_SVG)}"
          onerror="this.onerror=null;this.src=IMAGEN_PLACEHOLDER_SVG"
          alt="${titulo_seguro}"
          class="imagen_propiedad"
          loading="lazy"
        />
        <div class="degradado_imagen_propiedad" aria-hidden="true"></div>
        ${prop.badge ? `<span class="badge_propiedad">${escapar_html(prop.badge)}</span>` : ''}
        <span class="badge_modo ${escapar_html(prop.modo)}" aria-label="Modo: ${escapar_html(prop.modo)}">
          ${escapar_html(modo_etiqueta)}
        </span>
        <p class="precio_propiedad">${escapar_html(prop.precio_etiqueta)}</p>
        <button
          class="boton_favorito"
          data-favorito="${prop.es_favorito ? 'true' : 'false'}"
          aria-label="Agregar a favoritos: ${titulo_seguro}"
          onclick="event.stopPropagation(); alternar_favorito(this, ${prop.id})"
        >
          <svg width="20" height="20" fill="${prop.es_favorito ? '#C5A365' : 'none'}" stroke="${prop.es_favorito ? '#C5A365' : 'currentColor'}" stroke-width="2" viewBox="0 0 24 24">
            <path style="fill:${prop.es_favorito ? '#C5A365' : 'none'};stroke:${prop.es_favorito ? '#C5A365' : 'currentColor'}" d="M20.84 4.61a5.5 5.5 0 0 0-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 0 0-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 0 0 0-7.78z"/>
          </svg>
        </button>
      </div>
      <div class="cuerpo_tarjeta">
        <h3 class="nombre_propiedad">${titulo_seguro}</h3>
        <p class="ubicacion_propiedad">
          <svg width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"/>
            <circle cx="12" cy="10" r="3"/>
          </svg>
          ${ubicacion_segura}
        </p>
        <p class="especificaciones_propiedad" aria-label="Especificaciones: ${especificaciones.join(', ')}">
          ${espec_html} ${icono_mascota}
        </p>
      </div>
    </article>
  `;
}

function mostrar_esqueleto_propiedades(cantidad = 6) {
  const contenedor = obtener_elemento('grilla_propiedades');
  if (!contenedor) return;

  const tarjeta_esqueleto = `
    <div class="tarjeta_esqueleto" aria-hidden="true">
      <div class="esqueleto_imagen"></div>
      <div class="esqueleto_linea esqueleto_linea--media"></div>
      <div class="esqueleto_linea esqueleto_linea--corta"></div>
    </div>
  `;

  contenedor.innerHTML = tarjeta_esqueleto.repeat(cantidad);
}

function renderizar_grilla_propiedades() {
  const contenedor = obtener_elemento('grilla_propiedades');
  const contador   = obtener_elemento('contador_resultados');
  if (!contenedor) return;

  const filtradas = obtener_propiedades_filtradas();

  if (contador) {
    const texto_base = filtradas.length === 1
      ? '1 propiedad encontrada'
      : `${filtradas.length} propiedades encontradas`;
    contador.textContent = estado.filtrar_por_area_mapa
      ? `${texto_base} en el área del mapa`
      : texto_base;
  }

  const boton_ver_resultados = obtener_elemento('boton_ver_resultados_filtros');
  if (boton_ver_resultados) {
    boton_ver_resultados.textContent = filtradas.length === 1
      ? 'Ver 1 propiedad'
      : `Ver ${filtradas.length} propiedades`;
  }

  if (filtradas.length === 0) {
    contenedor.innerHTML = `
      <div class="estado_vacio" style="grid-column:1/-1" role="status" aria-live="polite">
        <p class="icono_vacio" aria-hidden="true">🏘️</p>
        <p class="titulo_vacio">Sin resultados</p>
        <p class="descripcion_vacio">${estado.filtrar_por_area_mapa ? 'No hay propiedades en esta zona del mapa. Aleja el zoom o limpia los filtros.' : 'No encontramos propiedades con los filtros actuales.'}</p>
        <button class="boton_limpiar_grande" onclick="limpiar_filtros()">
          Limpiar filtros
        </button>
      </div>
    `;
    return;
  }

  contenedor.innerHTML = filtradas.map(crear_html_tarjeta).join('');
}

function renderizar_propiedades(opciones = {}) {
  const ajustar_mapa = opciones.ajustar_mapa !== undefined ? opciones.ajustar_mapa : true;
  renderizar_grilla_propiedades();
  actualizar_marcadores_mapa({ ajustar_vista: ajustar_mapa });
}

async function alternar_favorito(boton, id_propiedad) {
  const usuario = obtener_usuario_actual();
  const token = localStorage.getItem('token');

  if (!usuario || !token) {
    mostrar_notificacion('Inicia sesión para guardar propiedades en favoritos.', 'info');
    return;
  }

  if (usuario.idRol === 2) {
    mostrar_notificacion('Solo los compradores pueden guardar favoritos.', 'info');
    return;
  }

  const svg = boton.querySelector('path');
  if (!svg) return;

  const activo = boton.dataset.favorito === 'true';
  const metodo = activo ? 'DELETE' : 'POST';

  try {
    const resp = await fetch(`${API_URL}/Favorito/${id_propiedad}`, {
      method: metodo,
      headers: { Authorization: `Bearer ${token}` }
    });

    if (!resp.ok && resp.status !== 409) {
      throw new Error('No se pudo actualizar tus favoritos.');
    }

    const nuevoEstado = !activo;
    boton.dataset.favorito = nuevoEstado ? 'true' : 'false';
    svg.style.fill = nuevoEstado ? '#C5A365' : 'none';
    svg.style.stroke = nuevoEstado ? '#C5A365' : 'currentColor';

    const prop = estado.propiedades.find(p => p.id === id_propiedad);
    if (prop) prop.es_favorito = nuevoEstado;

    if (estado.solo_favoritos && !nuevoEstado) {
      renderizar_propiedades({ ajustar_mapa: false });
    }

    mostrar_notificacion(nuevoEstado ? 'Guardado en favoritos' : 'Removido de favoritos', nuevoEstado ? 'exito' : 'info');
  } catch (error) {
    console.error(error);
    mostrar_notificacion(error.message || 'Error al actualizar favoritos.', 'error');
  }
}

function navegar_a_detalle(id_propiedad) {
  localStorage.setItem('filtros_activos', JSON.stringify({
    tipos: Array.from(estado.filtros.tipos),
    precio_max: estado.filtros.precio_max,
    area_max: estado.filtros.area_max,
    habitaciones: estado.filtros.habitaciones,
    banos: estado.filtros.banos,
    estacionamientos: estado.filtros.estacionamientos,
    mascotas: estado.filtros.mascotas,
    modo_navegacion: estado.modo_navegacion
  }));
  
  window.location.href = `pantalla_detalle.html?id=${id_propiedad}`;
}

/* ════════════════════════════════════════════════════════════
   INICIALIZACIÓN
════════════════════════════════════════════════════════════ */

function inicializar_app() {
  restaurar_filtros();
  sincronizar_ui_filtros();

  if (typeof window.matchMedia === 'function') {
    const consulta_movil = window.matchMedia('(max-width: 1023px)');
    const manejar_cambio_viewport = evento => {
      estado.sidebar_abierto = !evento.matches;
      sincronizar_ui_filtros();
      sincronizar_ui_mapa_ampliado();
    };
    if (typeof consulta_movil.addEventListener === 'function') {
      consulta_movil.addEventListener('change', manejar_cambio_viewport);
    }
  }

  document.addEventListener('keydown', evento => {
    if (evento.key === 'Escape') {
      cerrar_menu_movil();
      cerrar_menu_usuario();
      if (estado.mapa_ampliado) cerrar_mapa_ampliado();
      if (es_vista_movil() && estado.sidebar_abierto) cerrar_panel_filtros();
    }
  });

  document.addEventListener('keydown', evento => {
    if (evento.key === 'Enter' && evento.target.classList.contains('tarjeta_propiedad')) {
      const tarjeta = evento.target;
      const onclickValue = tarjeta.getAttribute('onclick');
      if (onclickValue) {
        const match = onclickValue.match(/navegar_a_detalle\((\d+)\)/);
        if (match) {
          navegar_a_detalle(Number.parseInt(match[1], 10));
        }
      }
    }
  });

  void cargar_propiedades();
  void cargar_filtro_tipo_inmueble();
  void cargar_filtro_ubicacion();
  void cargar_caracteristicas_filtro();
  verificar_autenticacion();

  // Cerrar menú de usuario al hacer clic fuera
  document.addEventListener('click', function(evento) {
    const contenedorMenu = document.querySelector('.contenedor_menu_usuario');
    const menu = document.getElementById('menu_usuario');
    
    if (contenedorMenu && menu && !menu.classList.contains('menu_usuario--oculto')) {
      if (!contenedorMenu.contains(evento.target)) {
        cerrar_menu_usuario();
      }
    }
  });
}

function restaurar_filtros() {
  const filtros_guardados = localStorage.getItem('filtros_activos');
  if (filtros_guardados) {
    try {
      const filtros = JSON.parse(filtros_guardados);
      
      if (filtros.tipos && Array.isArray(filtros.tipos)) {
        filtros.tipos.forEach(tipo => {
          estado.filtros.tipos.add(tipo);
          const checkbox = document.querySelector(`.checkbox_tipo[value="${tipo}"]`);
          if (checkbox) checkbox.checked = true;
        });
      }
      
      if (filtros.precio_max !== undefined && filtros.precio_max !== null) {
        estado.filtros.precio_max = filtros.precio_max;
        const deslizador = obtener_elemento('deslizador_precio');
        const etiqueta = obtener_elemento('valor_precio_actual');
        const relleno = obtener_elemento('relleno_deslizador');
        
        if (deslizador) deslizador.value = filtros.precio_max;
        if (etiqueta) etiqueta.textContent = formatear_precio(filtros.precio_max);
        if (relleno) relleno.style.width = filtros.precio_max + '%';
      }

      if (filtros.area_max !== undefined && filtros.area_max !== null) {
        actualizar_filtro_area(filtros.area_max);
      }
      
      ['habitaciones', 'banos', 'pisos'].forEach(grupo => {
        if (filtros[grupo] !== undefined && filtros[grupo] !== null) {
          estado.filtros[grupo] = filtros[grupo];
          const pastilla = document.querySelector(`.pastilla[data-grupo="${grupo}"][data-valor="${filtros[grupo]}"]`);
          if (pastilla) pastilla.classList.add('activa');
        }
      });

      if (filtros.estacionamientos) {
        estado.filtros.estacionamientos = true;
        const checkbox_parq = obtener_elemento('checkbox_estacionamiento');
        if (checkbox_parq) checkbox_parq.checked = true;
      }
      
      if (filtros.mascotas) {
        estado.filtros.mascotas = true;
        const checkbox_mascotas = obtener_elemento('checkbox_pet_friendly');
        if (checkbox_mascotas) checkbox_mascotas.checked = true;
      }
      
      if (filtros.modo_navegacion) {
        estado.modo_navegacion = filtros.modo_navegacion;
        const boton_modo = document.querySelector(`[data-modo="${filtros.modo_navegacion === 'todos' ? '' : filtros.modo_navegacion}"]`);
        if (boton_modo) {
          document.querySelectorAll('[data-modo]').forEach(b => b.classList.remove('activo'));
          boton_modo.classList.add('activo');
        }
        
        const titulo = obtener_elemento('titulo_seccion');
        if (titulo) {
          const titulos = {
            todos:    'Descubre tu próximo hogar',
            arriendo: 'Propiedades en arriendo',
            compra:   'Propiedades en compra',
          };
          titulo.textContent = titulos[estado.modo_navegacion] ?? titulos.todos;
        }
      }
      
      actualizar_estado_botones_filtros();
      localStorage.removeItem('filtros_activos');
    } catch (e) {
      console.error('Error al restaurar filtros:', e);
    }
  }
}

document.addEventListener('DOMContentLoaded', inicializar_app);

let mapa_leaflet = null;
let capa_marcadores_mapa = null;
let _ajustando_vista_mapa = false;

/**
 * El mapa va en position: fixed (siempre del alto de la pantalla). Esta función
 * lo alinea con su columna (.panel_mapa) y lo pega justo debajo del header
 * mientras éste sea visible; cuando el header sale de pantalla, el mapa sube a 0.
 */
function posicionar_mapa_fijo() {
  const panel = document.querySelector('.panel_mapa');
  const fijo = panel ? panel.querySelector('.mapa_fijo') : null;
  if (!panel || !fijo) return;

  const header = document.querySelector('.barra_navegacion');
  const base = header ? Math.max(header.getBoundingClientRect().bottom, 0) : 0;
  fijo.style.setProperty('--mapa-top', base + 'px');

  if (!es_vista_movil() && !estado.mapa_ampliado) {
    const rect = panel.getBoundingClientRect();
    fijo.style.setProperty('--mapa-left', rect.left + 'px');
    fijo.style.setProperty('--mapa-ancho', rect.width + 'px');
  }
}

function sincronizar_ui_mapa_ampliado() {
  const panel = obtener_elemento('panel_mapa_principal') || document.querySelector('.panel_mapa');
  const boton = obtener_elemento('boton_ampliar_mapa');
  const texto = obtener_elemento('texto_boton_ampliar_mapa');
  const icono_expandir = obtener_elemento('icono_expandir_mapa');
  const icono_contraer = obtener_elemento('icono_contraer_mapa');

  if (panel) {
    panel.classList.toggle('panel_mapa--ampliado', estado.mapa_ampliado);
  }

  if (boton) {
    boton.setAttribute('aria-expanded', String(estado.mapa_ampliado));
    boton.setAttribute('aria-label', estado.mapa_ampliado ? 'Reducir mapa' : 'Ampliar mapa');
  }

  if (texto) {
    texto.textContent = estado.mapa_ampliado ? 'Reducir mapa' : 'Ampliar mapa';
  }

  if (icono_expandir) icono_expandir.classList.toggle('oculto', estado.mapa_ampliado);
  if (icono_contraer) icono_contraer.classList.toggle('oculto', !estado.mapa_ampliado);

  actualizar_bloqueo_scroll_movil();
  posicionar_mapa_fijo();

  if (mapa_leaflet) {
    requestAnimationFrame(() => mapa_leaflet.invalidateSize());
    setTimeout(() => {
      if (mapa_leaflet) mapa_leaflet.invalidateSize();
    }, 260);
  }
}

function alternar_ampliar_mapa() {
  estado.mapa_ampliado = !estado.mapa_ampliado;
  if (estado.mapa_ampliado) {
    cerrar_menu_usuario();
    if (es_vista_movil() && estado.sidebar_abierto) {
      cerrar_panel_filtros();
    }
  }
  sincronizar_ui_mapa_ampliado();
}

function abrir_mapa_ampliado() {
  cerrar_menu_usuario();
  if (es_vista_movil() && estado.sidebar_abierto) {
    cerrar_panel_filtros();
  }
  estado.mapa_ampliado = true;
  sincronizar_ui_mapa_ampliado();
}

function cerrar_mapa_ampliado() {
  estado.mapa_ampliado = false;
  sincronizar_ui_mapa_ampliado();
}

let _mapa_raf = null;
function programar_posicion_mapa() {
  if (_mapa_raf) return;
  _mapa_raf = requestAnimationFrame(() => {
    _mapa_raf = null;
    posicionar_mapa_fijo();
  });
}

function obtener_radio_cluster_px(zoom) {
  if (zoom <= 11) return 75;
  if (zoom <= 14) return 62;
  if (zoom <= 16) return 46;
  return 0;
}

function agrupar_propiedades_mapa(propiedades, zoom) {
  if (!mapa_leaflet || propiedades.length === 0) return [];

  const ordenadas = [...propiedades].sort((a, b) => a.id - b.id);
  const puntos = ordenadas.map(prop => ({
    prop,
    pixel: mapa_leaflet.project([prop.latitud, prop.longitud], zoom),
  }));

  const radio_px = obtener_radio_cluster_px(zoom);

  // Cuando el zoom es alto (>= 17), separar todos los inmuebles individualmente.
  // Si dos inmuebles comparten exactamente el mismo edificio/coordenada, distribuirlos en círculo.
  if (radio_px === 0) {
    const grupos_coincidentes = [];
    const visitados = new Set();

    for (let i = 0; i < puntos.length; i++) {
      if (visitados.has(i)) continue;
      visitados.add(i);
      const grupo = [puntos[i]];

      for (let j = i + 1; j < puntos.length; j++) {
        if (visitados.has(j)) continue;
        if (puntos[i].pixel.distanceTo(puntos[j].pixel) <= 14) {
          visitados.add(j);
          grupo.push(puntos[j]);
        }
      }
      grupos_coincidentes.push(grupo);
    }

    const marcadores = [];
    grupos_coincidentes.forEach(grupo => {
      if (grupo.length === 1) {
        const { prop } = grupo[0];
        marcadores.push({
          es_cluster: false,
          latlng: [prop.latitud, prop.longitud],
          propiedades: [prop],
        });
        return;
      }

      const cx = grupo.reduce((acc, item) => acc + item.pixel.x, 0) / grupo.length;
      const cy = grupo.reduce((acc, item) => acc + item.pixel.y, 0) / grupo.length;
      const radio_espiral = 24;

      grupo.forEach((item, idx) => {
        const angulo = (2 * Math.PI * idx) / grupo.length;
        const punto_desplazado = L.point(
          cx + Math.cos(angulo) * radio_espiral,
          cy + Math.sin(angulo) * radio_espiral
        );
        const latlng_sep = mapa_leaflet.unproject(punto_desplazado, zoom);
        marcadores.push({
          es_cluster: false,
          latlng: [latlng_sep.lat, latlng_sep.lng],
          propiedades: [item.prop],
        });
      });
    });

    return marcadores;
  }

  // Agrupación greedy por distancia en píxeles respecto al centroide actual del cluster
  const clusters = [];
  const visitados = new Set();

  for (let i = 0; i < puntos.length; i++) {
    if (visitados.has(i)) continue;
    visitados.add(i);

    const grupo = [puntos[i].prop];
    let suma_x = puntos[i].pixel.x;
    let suma_y = puntos[i].pixel.y;

    for (let j = i + 1; j < puntos.length; j++) {
      if (visitados.has(j)) continue;
      const centro_actual = L.point(suma_x / grupo.length, suma_y / grupo.length);
      if (centro_actual.distanceTo(puntos[j].pixel) <= radio_px) {
        visitados.add(j);
        grupo.push(puntos[j].prop);
        suma_x += puntos[j].pixel.x;
        suma_y += puntos[j].pixel.y;
      }
    }

    if (grupo.length === 1) {
      clusters.push({
        es_cluster: false,
        latlng: [grupo[0].latitud, grupo[0].longitud],
        propiedades: grupo,
      });
    } else {
      const lat_prom = grupo.reduce((acc, p) => acc + p.latitud, 0) / grupo.length;
      const lng_prom = grupo.reduce((acc, p) => acc + p.longitud, 0) / grupo.length;
      clusters.push({
        es_cluster: true,
        latlng: [lat_prom, lng_prom],
        propiedades: grupo,
      });
    }
  }

  return clusters;
}

function crear_html_popup_propiedad(prop) {
  const titulo_seguro = escapar_html(prop.titulo || 'Inmueble disponible');
  const ubicacion_base = prop.direccion ? `${prop.direccion} · ${prop.ubicacion || ''}` : (prop.ubicacion || `${prop.ciudad ?? ''} ${prop.localidad ?? ''}`);
  const ubicacion_segura = escapar_html(ubicacion_base);
  const modo_etiqueta = prop.modo === 'compra' ? 'Compra' : 'Arriendo';

  const specs = [];
  if (prop.hab > 0) specs.push(`${prop.hab} hab`);
  if (prop.banos > 0) specs.push(`${prop.banos} baños`);
  if (prop.area > 0) specs.push(`${prop.area} m²`);
  const specs_texto = specs.length > 0 ? specs.join(' · ') : (prop.tipo || 'Inmueble verificado');

  return `
    <div class="popup_propiedad_mapa">
      <div class="popup_propiedad__imagen_wrap">
        <img
          src="${escapar_html(prop.imagen || IMAGEN_PLACEHOLDER_SVG)}"
          onerror="this.onerror=null;this.src=IMAGEN_PLACEHOLDER_SVG"
          alt="${titulo_seguro}"
          class="popup_propiedad__imagen"
        />
        <div class="popup_propiedad__degradado" aria-hidden="true"></div>
        <span class="popup_propiedad__modo ${escapar_html(prop.modo)}">${escapar_html(modo_etiqueta)}</span>
        <p class="popup_propiedad__precio">${escapar_html(prop.precio_etiqueta)}</p>
      </div>
      <div class="popup_propiedad__cuerpo">
        <h4 class="popup_propiedad__titulo">${titulo_seguro}</h4>
        <p class="popup_propiedad__ubicacion">${ubicacion_segura}</p>
        <p class="popup_propiedad__specs">${escapar_html(specs_texto)}</p>
        <div class="popup_propiedad__apartado_accion">
          <button type="button" class="popup_propiedad__boton_detalle" onclick="navegar_a_detalle(${prop.id})">
            <span>Ver detalles del inmueble</span>
            <span aria-hidden="true">→</span>
          </button>
        </div>
      </div>
    </div>
  `;
}

function crear_marcador_cluster_leaflet(grupo) {
  const cantidad = grupo.propiedades.length;
  const clase_tamano = cantidad >= 25
    ? 'marcador_cluster--grande'
    : cantidad >= 10
      ? 'marcador_cluster--mediano'
      : 'marcador_cluster--pequeno';
  const tamano_px = cantidad >= 25 ? 62 : cantidad >= 10 ? 52 : 44;

  const icono = L.divIcon({
    className: 'icono_leaflet_rever',
    html: `<div class="marcador_cluster ${clase_tamano}" aria-label="${cantidad} inmuebles agrupados">+${cantidad}</div>`,
    iconSize: [tamano_px, tamano_px],
    iconAnchor: [tamano_px / 2, tamano_px / 2],
  });

  const marcador = L.marker(grupo.latlng, { icon: icono, zIndexOffset: 200 + Math.min(cantidad, 200) });
  marcador.bindTooltip(
    `${cantidad} inmuebles en esta zona — Haz clic para acercar`,
    { direction: 'top', offset: [0, -(tamano_px / 2)] }
  );

  marcador.on('click', () => {
    if (!mapa_leaflet) return;
    const zoom_actual = mapa_leaflet.getZoom();
    const bounds = L.latLngBounds(grupo.propiedades.map(p => [p.latitud, p.longitud]));
    const distancia = bounds.getSouthWest().distanceTo(bounds.getNorthEast());
    const zoom_objetivo = mapa_leaflet.getBoundsZoom(bounds, false, L.point(55, 55));

    if (distancia < 35 || zoom_objetivo <= zoom_actual) {
      mapa_leaflet.flyTo(bounds.getCenter(), Math.min(zoom_actual + 2, 18), { duration: 0.45 });
    } else {
      mapa_leaflet.flyToBounds(bounds, {
        padding: [55, 55],
        maxZoom: Math.min(Math.max(zoom_actual + 2, 15), 17),
        duration: 0.45,
      });
    }
  });

  return marcador;
}

function crear_marcador_propiedad_leaflet(grupo) {
  const prop = grupo.propiedades[0];
  const precio_corto = escapar_html(formatear_precio_corto_mapa(prop.precio));
  const clase_modo = prop.modo === 'arriendo' ? 'marcador_propiedad_pin--arriendo' : '';

  const icono = L.divIcon({
    className: 'icono_leaflet_rever',
    html: `
      <div class="marcador_propiedad_pin ${clase_modo}" title="${escapar_html(prop.titulo)}">
        <span class="marcador_propiedad_pin__punto" aria-hidden="true"></span>
        <span>${precio_corto}</span>
      </div>
    `,
    iconSize: [0, 0],
    iconAnchor: [0, 0],
  });

  const marcador = L.marker(grupo.latlng, { icon: icono, zIndexOffset: 100 });

  marcador.bindPopup(crear_html_popup_propiedad(prop), {
    className: 'popup_leaflet_rever',
    maxWidth: 264,
    minWidth: 248,
    offset: [0, -30],
    autoPanPadding: [24, 24],
    closeButton: true,
  });

  marcador.on('popupopen', () => {
    const el = marcador.getElement()?.querySelector('.marcador_propiedad_pin');
    if (el) el.classList.add('marcador_propiedad_pin--activo');
  });

  marcador.on('popupclose', () => {
    const el = marcador.getElement()?.querySelector('.marcador_propiedad_pin');
    if (el) el.classList.remove('marcador_propiedad_pin--activo');
  });

  return marcador;
}

function actualizar_resumen_area_mapa() {
  const descripcion = obtener_elemento('descripcion_tarjeta_mapa');
  const badge = obtener_elemento('badge_en_vista_mapa');
  if (!descripcion && !badge) return;

  const base = obtener_propiedades_filtradas_base();
  if (!mapa_leaflet) {
    if (badge) badge.textContent = `${base.length} total`;
    if (descripcion) descripcion.textContent = 'Inicializando mapa interactivo...';
    return;
  }

  const limites = mapa_leaflet.getBounds();
  const en_vista = base.filter(p => limites.contains([p.latitud, p.longitud])).length;

  if (badge) {
    badge.textContent = `${en_vista} en vista`;
  }

  if (descripcion) {
    if (base.length === 0) {
      descripcion.textContent = 'No hay inmuebles aprobados que coincidan con los filtros.';
    } else if (en_vista === 0) {
      descripcion.textContent = `0 inmuebles visibles en esta zona (${base.length} en el listado). Usa "Ver todas".`;
    } else {
      const singular_plural = en_vista === 1 ? '1 inmueble disponible' : `${en_vista} inmuebles disponibles`;
      descripcion.textContent = `${singular_plural} en esta área. Acerca o pulsa un grupo (+N) para explorar.`;
    }
  }
}

function actualizar_boton_filtro_area_mapa() {
  const boton = obtener_elemento('boton_filtrar_area_mapa');
  if (!boton) return;

  boton.setAttribute('aria-pressed', estado.filtrar_por_area_mapa ? 'true' : 'false');
  boton.classList.toggle('activo', estado.filtrar_por_area_mapa);
  boton.textContent = estado.filtrar_por_area_mapa
    ? 'Mostrando solo esta área ✓'
    : 'Filtrar lista en esta área';
}

function alternar_filtro_area_mapa() {
  estado.filtrar_por_area_mapa = !estado.filtrar_por_area_mapa;
  actualizar_boton_filtro_area_mapa();
  actualizar_estado_botones_filtros();
  renderizar_grilla_propiedades();
  actualizar_resumen_area_mapa();
}

function ajustar_vista_mapa_propiedades() {
  if (!mapa_leaflet) return;
  const propiedades = obtener_propiedades_filtradas_base();
  if (propiedades.length === 0) {
    mapa_leaflet.setView([4.653332, -74.083652], 12);
    return;
  }

  const bounds = L.latLngBounds(propiedades.map(p => [p.latitud, p.longitud]));
  _ajustando_vista_mapa = true;
  if (propiedades.length === 1 || bounds.getSouthWest().distanceTo(bounds.getNorthEast()) < 50) {
    mapa_leaflet.setView(bounds.getCenter(), 15, { animate: true });
  } else {
    mapa_leaflet.fitBounds(bounds, { padding: [48, 48], maxZoom: 15, animate: true });
  }
  setTimeout(() => { _ajustando_vista_mapa = false; }, 150);
}

function alternar_ayuda_mapa() {
  const burbuja = obtener_elemento('burbuja_ayuda_mapa');
  const boton = obtener_elemento('boton_ayuda_mapa');
  if (!burbuja || !boton) return;

  const oculta = burbuja.classList.toggle('oculto');
  boton.setAttribute('aria-expanded', !oculta ? 'true' : 'false');
}

function actualizar_marcadores_mapa(opciones = {}) {
  if (!mapa_leaflet || !capa_marcadores_mapa) return;

  const propiedades = obtener_propiedades_filtradas_base();
  const ajustar_vista = Boolean(opciones.ajustar_vista) && !estado.filtrar_por_area_mapa;

  if (ajustar_vista && propiedades.length > 0 && !_ajustando_vista_mapa) {
    ajustar_vista_mapa_propiedades();
  }

  capa_marcadores_mapa.clearLayers();
  const zoom = mapa_leaflet.getZoom();
  const grupos = agrupar_propiedades_mapa(propiedades, zoom);

  grupos.forEach(grupo => {
    const marcador = grupo.es_cluster
      ? crear_marcador_cluster_leaflet(grupo)
      : crear_marcador_propiedad_leaflet(grupo);
    capa_marcadores_mapa.addLayer(marcador);
  });

  actualizar_resumen_area_mapa();
}

function initMap() {
  const contenedor = document.getElementById('map');
  if (!contenedor || typeof L === 'undefined') return;

  // Coordenadas iniciales (Bogotá)
  const latitud = 4.653332;
  const longitud = -74.083652;

  posicionar_mapa_fijo();
  window.addEventListener('scroll', programar_posicion_mapa, { passive: true });
  window.addEventListener('resize', programar_posicion_mapa);
  const panel_mapa = document.querySelector('.panel_mapa');
  if (panel_mapa && 'ResizeObserver' in window) {
    new ResizeObserver(programar_posicion_mapa).observe(panel_mapa);
  }

  // 1. Crear el mapa
  mapa_leaflet = L.map('map').setView([latitud, longitud], 12);

  // 2. Cargar las imágenes del mapa desde Esri World Street Map (sin API key ni bloqueo)
  L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}', {
    maxZoom: 19,
    attribution: 'Tiles © Esri'
  }).addTo(mapa_leaflet);

  // 3. Capa dinámica de marcadores y clusters
  capa_marcadores_mapa = L.layerGroup().addTo(mapa_leaflet);

  mapa_leaflet.on('zoomend', () => {
    actualizar_marcadores_mapa({ ajustar_vista: false });
  });

  mapa_leaflet.on('moveend', () => {
    actualizar_resumen_area_mapa();
    if (estado.filtrar_por_area_mapa) {
      renderizar_grilla_propiedades();
    }
  });

  // 4. Recalcular el tamaño cuando cambie el contenedor
  //    (abrir/cerrar filtros, redimensionar ventana, etc.)
  if ('ResizeObserver' in window) {
    new ResizeObserver(() => mapa_leaflet.invalidateSize()).observe(contenedor);
  } else {
    window.addEventListener('resize', () => mapa_leaflet.invalidateSize());
  }
  setTimeout(() => {
    mapa_leaflet.invalidateSize();
    actualizar_marcadores_mapa({ ajustar_vista: estado.propiedades.length > 0 });
  }, 250);
}

// Ejecutar cuando se cargue la página
document.addEventListener('DOMContentLoaded', initMap);

function volver_a_inicio() {
  window.location.href = "index.html";
}
function ir_a_publicar() {
  window.location.href = "publicar_inmueble.html";
}
