/* ═══════════════════════════════════════════════════════
   mainpublicar_inmueble.js — Rever Plataforma Inmobiliaria
   
   ═══════════════════════════════════════════════════════ */

'use strict';

const API_URL = globalThis.API_BASE || (globalThis.location.port === '5500' ? 'https://localhost:7015/api' : '/api');

const LIMITES_CONTADORES = {
  piso: { min: 1, max: 200, inicial: 1 },
  habitaciones: { min: 0, max: 10, inicial: 1 },
  banios: { min: 0, max: 10, inicial: 1 },
};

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
  santa: [11.24079, -74.19904],
  villavicencio: [4.142, -73.62664],
  cucuta: [7.89391, -72.50782],
  ibague: [4.43889, -75.23222],
};

const COORDENADAS_LOCALIDADES = {
  usaquen: [4.7042, -74.0315],
  chapinero: [4.6458, -74.0631],
  'santa fe': [4.6097, -74.0702],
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
  'ciudad jardin': [3.3627, -76.5333],
  pance: [3.3323, -76.5382],
  granada: [3.4573, -76.5364],
  'alto prado': [10.9977, -74.8058],
  riomar: [11.0124, -74.8229],
  bocagrande: [10.4055, -75.5535],
};

const estado_publicar = {
  usuario_actual: null,
  fotos_seleccionadas: [],
  subiendo_fotos: 0,
  tipos_documento: [],
  documentos_seleccionados: new Map(),
  caracteristicas_disponibles: [],
  caracteristicas_seleccionadas: new Set(),
  nuevas_caracteristicas: [],
  busqueda_amenidades: '',
  contadores: { piso: 1, habitaciones: 1, banios: 1 },
  catalogo_localidades: [],
  modo_direccion: 'asistente',
  origen_direccion: 'vacia', // 'vacia' | 'usuario' | 'mapa'
  origen_pin: 'ninguno', // 'ninguno' | 'auto_direccion' | 'manual_mapa'
  ultima_consulta_geocodificada: '',
  sugerencia_direccion_pendiente: null,
  ubicacion_mapa: { latitud: 0, longitud: 0 },
  mapa: null,
  marcador: null,
};

let _timer_auto_geocodificar = null;
let _abort_geocodificar = null;
let _timer_auto_coordenadas = null;
let _abort_reversa = null;
let _sincronizando_internamente = false;

/* ──────────────────────────────────────────────────────
   0. UTILIDADES, SEGURIDAD Y NOTIFICACIONES
   ────────────────────────────────────────────────────── */
function normalizar_texto(texto) {
  return String(texto || '')
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .trim();
}

function escapar_html(valor) {
  return String(valor ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function obtener_iniciales(nombre) {
  const partes = String(nombre || 'US').trim().split(/\s+/).filter(Boolean);
  if (partes.length === 0) return 'US';
  return partes.map((p) => p[0]).join('').slice(0, 2).toUpperCase();
}

function obtener_id(objeto, nombres_preferidos = []) {
  for (const nombre of nombres_preferidos) {
    if (objeto[nombre] !== undefined && objeto[nombre] !== null) return objeto[nombre];
  }
  const clave = Object.keys(objeto).find((k) => k.toLowerCase().startsWith('id'));
  return clave ? objeto[clave] : undefined;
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
  notif.style.cssText =
    'padding:0.75rem 1.25rem;border-radius:0.5rem;font-size:0.875rem;font-weight:600;' +
    'box-shadow:0 4px 12px rgba(0,0,0,0.15);max-width:22rem;' +
    (colores[tipo] || colores.info);
  notif.textContent = mensaje;

  contenedor.appendChild(notif);
  globalThis.setTimeout(() => notif.remove(), 3500);
}

function mostrar_error_campo(idCampo, idError, mensaje) {
  const campo = document.getElementById(idCampo);
  const error = document.getElementById(idError);
  if (campo) campo.classList.add('campo_invalido');
  if (error) {
    error.textContent = mensaje;
    error.classList.remove('oculto');
  }
}

function limpiar_error_campo(idCampo, idError) {
  const campo = document.getElementById(idCampo);
  const error = document.getElementById(idError);
  if (campo) campo.classList.remove('campo_invalido');
  if (error) {
    error.textContent = '';
    error.classList.add('oculto');
  }
}

function mostrar_errores_formulario(mensajes) {
  let caja = document.getElementById('caja_errores');
  if (!caja) {
    caja = document.createElement('div');
    caja.id = 'caja_errores';
    caja.setAttribute('role', 'alert');
    caja.style.cssText =
      'background:#fdecea;border:1px solid #f5c2c0;color:#8a1f17;' +
      'padding:12px 16px;border-radius:8px;margin:8px 0;';
    document.querySelector('.barra_envio')?.before(caja);
  }
  caja.innerHTML =
    '<strong>No se pudo publicar:</strong>' +
    '<ul style="margin:8px 0 0 18px;list-style:disc;">' +
    mensajes.map((m) => `<li>${escapar_html(m)}</li>`).join('') +
    '</ul>';
}

function limpiar_errores_formulario() {
  document.getElementById('caja_errores')?.remove();
  [
    ['nombre_inmueble', 'error_nombre_inmueble'],
    ['tipo_inmueble', 'error_tipo_inmueble'],
    ['tipo_operacion', 'error_tipo_operacion'],
    ['precio', 'error_precio'],
    ['estrato', 'error_estrato'],
    ['ciudad', 'error_ciudad'],
    ['localidad', 'error_localidad'],
    ['direccion', 'error_direccion'],
    ['input_latitud_mapa', 'error_coordenadas_mapa'],
    ['input_longitud_mapa', 'error_coordenadas_mapa'],
    ['area', 'error_area'],
    ['descripcion', 'error_descripcion'],
    ['input_url_foto', 'error_url_foto'],
  ].forEach(([idCampo, idError]) => limpiar_error_campo(idCampo, idError));
}

/* ──────────────────────────────────────────────────────
   1. AUTENTICACIÓN Y DATOS DEL PROPIETARIO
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
  if (payload.exp && Date.now() >= payload.exp * 1000) return null;

  const idRolRaw = payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ?? payload.role;
  const idUsuarioRaw = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ?? payload.nameid ?? payload.sub;
  const correo = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ?? payload.unique_name ?? payload.email ?? '';

  return {
    idUsuario: Number.parseInt(idUsuarioRaw, 10),
    correo: String(correo || ''),
    idRol: Number.parseInt(idRolRaw, 10),
    nombre: String(payload.nombre || 'Usuario'),
  };
}

function pintar_datos_usuario({ nombre, correo, telefono, idRol }) {
  const iniciales = obtener_iniciales(nombre);
  const elNavAvatar = document.getElementById('nav_avatar_usuario');
  const elNavNombre = document.getElementById('nav_nombre_usuario');
  const elEnlaceAdmin = document.getElementById('enlace_panel_admin');
  const elPropAvatar = document.getElementById('prop_avatar');
  const elPropNombre = document.getElementById('prop_nombre');
  const elPropCorreo = document.getElementById('prop_correo');
  const elPropTelefono = document.getElementById('prop_telefono');

  if (elNavAvatar) elNavAvatar.textContent = iniciales;
  if (elNavNombre) elNavNombre.textContent = nombre || 'Usuario';
  if (elEnlaceAdmin) elEnlaceAdmin.classList.toggle('oculto', Number(idRol) !== 1);

  if (elPropAvatar) elPropAvatar.textContent = iniciales;
  if (elPropNombre) elPropNombre.textContent = nombre || 'Usuario';
  if (elPropCorreo) elPropCorreo.textContent = correo || '--';
  if (elPropTelefono) elPropTelefono.textContent = telefono || 'Sin teléfono';
}

function verificar_acceso_publicar() {
  const usuario = obtener_usuario_desde_token();
  if (!usuario || Number.isNaN(usuario.idUsuario)) {
    localStorage.removeItem('sesion_activa');
    localStorage.removeItem('token');
    localStorage.removeItem('usuario_actual');
    globalThis.location.href = `login.html?volver=${encodeURIComponent('publicar_inmueble.html')}`;
    return null;
  }

  if (usuario.idRol !== 1 && usuario.idRol !== 2) {
    globalThis.location.href = 'index.html';
    return null;
  }

  estado_publicar.usuario_actual = usuario;
  pintar_datos_usuario({
    nombre: usuario.nombre,
    correo: usuario.correo,
    telefono: 'Cargando...',
    idRol: usuario.idRol,
  });

  return usuario;
}

async function cargar_perfil_propietario() {
  const usuario = estado_publicar.usuario_actual;
  const token = localStorage.getItem('token');
  if (!usuario || !token) return;

  try {
    const resp = await fetch(`${API_URL}/Usuario/${usuario.idUsuario}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!resp.ok) return;
    const detalle = await resp.json();
    pintar_datos_usuario({
      nombre: detalle.nombre || usuario.nombre,
      correo: detalle.correo || usuario.correo,
      telefono: detalle.telefono || 'Sin teléfono',
      idRol: detalle.idRol || usuario.idRol,
    });
  } catch (error) {
    console.warn('No se pudo cargar el detalle del propietario:', error);
  }
}

function cerrar_sesion_publicar() {
  localStorage.removeItem('sesion_activa');
  localStorage.removeItem('token');
  localStorage.removeItem('usuario_actual');
  globalThis.location.href = 'login.html';
}

/* ──────────────────────────────────────────────────────
   2. CONTADORES NUMÉRICOS
   ────────────────────────────────────────────────────── */
function actualizar_visualizacion_contador(campo) {
  const limites = LIMITES_CONTADORES[campo];
  const valor = estado_publicar.contadores[campo];
  const el = document.getElementById(campo);
  if (el) el.textContent = String(valor);

  const btnRestar = document.querySelector(`[data-contador="${campo}"][data-accion="restar"]`);
  const btnSumar = document.querySelector(`[data-contador="${campo}"][data-accion="sumar"]`);
  if (btnRestar && limites) btnRestar.disabled = valor <= limites.min;
  if (btnSumar && limites) btnSumar.disabled = valor >= limites.max;
}

function cambiar_contador(campo, delta) {
  const limites = LIMITES_CONTADORES[campo];
  if (!limites) return;
  const siguiente = estado_publicar.contadores[campo] + delta;
  if (siguiente >= limites.min && siguiente <= limites.max) {
    estado_publicar.contadores[campo] = siguiente;
    actualizar_visualizacion_contador(campo);
  }
}

/* ──────────────────────────────────────────────────────
   3. SISTEMA ESTRUCTURADO DE DIRECCIÓN Y MAPA LEAFLET
   ────────────────────────────────────────────────────── */
function es_tipo_via_especial(tipo) {
  return tipo === 'Vereda' || tipo === 'Kilómetro' || tipo === 'Manzana';
}

function actualizar_visibilidad_campos_via() {
  const tipo = document.getElementById('dir_tipo_via')?.value || 'Calle';
  const esEspecial = es_tipo_via_especial(tipo);
  document.getElementById('grupo_campos_via_urbana')?.classList.toggle('oculto', esEspecial);
  document.getElementById('grupo_campo_via_especial')?.classList.toggle('oculto', !esEspecial);
}

function construir_direccion_desde_asistente() {
  const tipo = document.getElementById('dir_tipo_via')?.value || 'Calle';
  const complemento = document.getElementById('dir_complemento')?.value.trim() || '';

  let base = '';
  if (es_tipo_via_especial(tipo)) {
    const ref = document.getElementById('dir_referencia_especial')?.value.trim() || '';
    if (ref) base = `${tipo} ${ref}`;
  } else {
    const via = document.getElementById('dir_via_principal')?.value.trim() || '';
    const cruce = document.getElementById('dir_numero_cruce')?.value.trim() || '';
    const placa = document.getElementById('dir_placa')?.value.trim() || '';

    if (via && cruce && placa) {
      base = `${tipo} ${via} # ${cruce}-${placa}`;
    } else if (via && cruce) {
      base = `${tipo} ${via} # ${cruce}`;
    } else if (via) {
      base = `${tipo} ${via}`;
    }
  }

  let final = base;
  if (complemento) {
    final = base ? `${base}, ${complemento}` : complemento;
  }

  return final.slice(0, 200);
}

function actualizar_contador_direccion() {
  const input = document.getElementById('direccion');
  const contador = document.getElementById('contador_direccion');
  if (input && contador) {
    contador.textContent = `${input.value.length} / 200`;
  }
}

function sincronizar_direccion_asistente() {
  if (estado_publicar.modo_direccion !== 'asistente') return;
  const inputDireccion = document.getElementById('direccion');
  if (!inputDireccion) return;

  inputDireccion.value = construir_direccion_desde_asistente();
  actualizar_contador_direccion();

  if (!_sincronizando_internamente) {
    estado_publicar.origen_direccion = inputDireccion.value.trim() ? 'usuario' : 'vacia';
    ocultar_sugerencia_direccion_mapa();
    if (inputDireccion.value.trim()) {
      limpiar_error_campo('direccion', 'error_direccion');
    }
    programar_geocodificacion_automatica();
  }
}

function cambiar_modo_direccion(modo) {
  estado_publicar.modo_direccion = modo;
  const esAsistente = modo === 'asistente';

  document.getElementById('btn_modo_asistente')?.classList.toggle('pestana_direccion--activa', esAsistente);
  document.getElementById('btn_modo_asistente')?.setAttribute('aria-selected', String(esAsistente));

  document.getElementById('btn_modo_manual')?.classList.toggle('pestana_direccion--activa', !esAsistente);
  document.getElementById('btn_modo_manual')?.setAttribute('aria-selected', String(!esAsistente));

  document.getElementById('panel_asistente_direccion')?.classList.toggle('oculto', !esAsistente);

  const inputDireccion = document.getElementById('direccion');
  if (inputDireccion) {
    inputDireccion.readOnly = esAsistente;
    if (esAsistente) {
      const construida = construir_direccion_desde_asistente();
      if (construida) inputDireccion.value = construida;
    } else if (!_sincronizando_internamente) {
      inputDireccion.focus();
    }
    actualizar_contador_direccion();
  }
}

function agregar_prefijo_complemento(prefijo) {
  const input = document.getElementById('dir_complemento');
  if (!input) return;

  const actual = input.value.trim();
  if (!actual) {
    input.value = prefijo;
  } else if (!actual.toLowerCase().includes(prefijo.trim().toLowerCase())) {
    input.value = `${actual}, ${prefijo}`;
  }
  input.focus();
  sincronizar_direccion_asistente();
}

function limpiar_complemento_para_geocodificar(direccion) {
  let limpia = String(direccion || '').trim();
  if (!limpia) return '';

  // Quitar complementos de unidad/interior que confunden a los geocodificadores
  limpia = limpia.replace(
    /,\s*(?:apto|apartamento|casa|torre|interior|int\.?|conjunto|oficina|local|piso|bloque|etapa)\b.*$/i,
    ''
  );
  return limpia.replace(/\s+/g, ' ').trim();
}

function normalizar_formato_direccion_colombiana(texto) {
  let dir = String(texto || '').replace(/\s+/g, ' ').trim();
  if (!dir) return '';

  const reemplazos = [
    [/^(?:ac|av\.?\s*calle)\s+/i, 'Avenida Calle '],
    [/^(?:ak|av\.?\s*carrera|av\.?\s*cra\.?)\s+/i, 'Avenida Carrera '],
    [/^(?:av|ave)\.?\s+/i, 'Avenida '],
    [/^(?:cl|cll|c)\.?\s+(?=\d)/i, 'Calle '],
    [/^(?:kr|cra|cr|k)\.?\s+(?=\d)/i, 'Carrera '],
    [/^(?:dg|diag)\.?\s+(?=\d)/i, 'Diagonal '],
    [/^(?:tv|tr|trans)\.?\s+(?=\d)/i, 'Transversal '],
  ];

  for (const [patron, valor] of reemplazos) {
    if (patron.test(dir)) {
      dir = dir.replace(patron, valor);
      break;
    }
  }

  // Convertir formato Esri "Carrera 15 100-20" -> "Carrera 15 # 100-20"
  dir = dir.replace(
    /^((?:Avenida\s+Calle|Avenida\s+Carrera|Calle|Carrera|Avenida|Diagonal|Transversal|Circular|Autopista)\s+[0-9A-Za-z-]+)\s+(\d+[A-Za-z]?(?:-\d+[A-Za-z]?)?)$/i,
    '$1 # $2'
  );

  return dir;
}

function desglosar_direccion_para_asistente(direccionBase) {
  const dir = normalizar_formato_direccion_colombiana(direccionBase);
  const tiposPermitidos = [
    'Avenida Calle',
    'Avenida Carrera',
    'Calle',
    'Carrera',
    'Avenida',
    'Diagonal',
    'Transversal',
    'Circular',
    'Autopista',
  ];

  const patron = new RegExp(
    `^(${tiposPermitidos.join('|')})\\s+([0-9A-Za-zÁÉÍÓÚÑáéíóúñ\\-]+?)\\s*(?:#|No\\.?|N°)\\s*([0-9A-Za-z]+)(?:\\s*-\\s*([0-9A-Za-z]+))?$`,
    'i'
  );

  const match = dir.match(patron);
  if (!match) return null;

  const tipoCanonico = tiposPermitidos.find((t) => t.toLowerCase() === match[1].toLowerCase()) || 'Calle';
  return {
    tipoVia: tipoCanonico,
    viaPrincipal: match[2].trim().slice(0, 20),
    cruce: match[3].trim().slice(0, 20),
    placa: (match[4] || '').trim().slice(0, 20),
  };
}

function distancia_metros(lat1, lng1, lat2, lng2) {
  const rad = Math.PI / 180;
  const dLat = (lat2 - lat1) * rad;
  const dLng = (lng2 - lng1) * rad;
  const a =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(lat1 * rad) * Math.cos(lat2 * rad) * Math.sin(dLng / 2) ** 2;
  return 6371000 * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
}

function parsear_coordenada_texto(valor) {
  const limpio = String(valor ?? '').trim().replace(',', '.');
  if (!limpio) return null;
  if (!/^-?\d+(?:\.\d+)?$/.test(limpio)) return Number.NaN;
  return Number.parseFloat(limpio);
}

function ocultar_sugerencia_direccion_mapa() {
  estado_publicar.sugerencia_direccion_pendiente = null;
  document.getElementById('sugerencia_direccion_mapa')?.classList.add('oculto');
}

function mostrar_sugerencia_direccion_mapa(datosDetectados) {
  const caja = document.getElementById('sugerencia_direccion_mapa');
  const texto = document.getElementById('texto_sugerencia_direccion_mapa');
  if (!caja || !texto || !datosDetectados?.direccionBase) return;

  estado_publicar.sugerencia_direccion_pendiente = datosDetectados;
  const resumen = [datosDetectados.direccionBase, datosDetectados.ciudadDetectada].filter(Boolean).join(', ');
  texto.textContent = `Dirección detectada en ese punto: ${resumen}`;
  caja.classList.remove('oculto');
}

function sincronizar_inputs_coordenadas(forzarTodos = false) {
  const inputLat = document.getElementById('input_latitud_mapa');
  const inputLng = document.getElementById('input_longitud_mapa');
  if (!inputLat || !inputLng) return;

  const { latitud, longitud } = estado_publicar.ubicacion_mapa;
  const tienePin = latitud !== 0 || longitud !== 0;

  const prevSync = _sincronizando_internamente;
  _sincronizando_internamente = true;
  try {
    if (forzarTodos || document.activeElement !== inputLat) {
      inputLat.value = tienePin ? latitud.toFixed(6) : '';
    }
    if (forzarTodos || document.activeElement !== inputLng) {
      inputLng.value = tienePin ? longitud.toFixed(6) : '';
    }
  } finally {
    _sincronizando_internamente = prevSync;
  }
}

function actualizar_texto_coordenadas(mensajePersonalizado = '') {
  const el = document.getElementById('estado_coordenadas_mapa');
  const btnLimpiar = document.getElementById('boton_limpiar_pin');
  const { latitud, longitud } = estado_publicar.ubicacion_mapa;
  const tienePin = latitud !== 0 || longitud !== 0;

  if (btnLimpiar) btnLimpiar.classList.toggle('oculto', !tienePin);
  if (!el) return;

  if (mensajePersonalizado) {
    el.textContent = mensajePersonalizado;
    return;
  }

  if (!tienePin) {
    el.textContent = 'Al escribir la dirección o publicar, guardaremos automáticamente la ubicación para el mapa del inicio.';
  } else if (estado_publicar.origen_pin === 'auto_direccion') {
    el.textContent = `Ubicación sugerida según la dirección (Lat: ${latitud.toFixed(6)}, Lng: ${longitud.toFixed(6)}). Arrastra el pin si necesitas ajustarla.`;
  } else {
    el.textContent = `Pin fijado en Latitud: ${latitud.toFixed(6)}, Longitud: ${longitud.toFixed(6)} (arrástralo para ajustar o pulsa "Restablecer ubicación").`;
  }
}

function establecer_pin_mapa(lat, lng, opciones = {}) {
  const centrar = typeof opciones === 'boolean' ? opciones : Boolean(opciones.centrar);
  const zoom = typeof opciones === 'object' && opciones.zoom ? opciones.zoom : 16;
  const origen = typeof opciones === 'object' && opciones.origen ? opciones.origen : 'manual_mapa';

  const latNum = Number(Number(lat).toFixed(6));
  const lngNum = Number(Number(lng).toFixed(6));
  estado_publicar.ubicacion_mapa = { latitud: latNum, longitud: lngNum };
  estado_publicar.origen_pin = origen;

  limpiar_error_campo('input_latitud_mapa', 'error_coordenadas_mapa');
  limpiar_error_campo('input_longitud_mapa', 'error_coordenadas_mapa');

  if (estado_publicar.mapa && typeof L !== 'undefined') {
    if (!estado_publicar.marcador) {
      estado_publicar.marcador = L.marker([latNum, lngNum], { draggable: true }).addTo(estado_publicar.mapa);
      estado_publicar.marcador.on('dragend', () => {
        const prevLat = estado_publicar.ubicacion_mapa.latitud;
        const prevLng = estado_publicar.ubicacion_mapa.longitud;
        const pos = estado_publicar.marcador.getLatLng();
        const dist = prevLat !== 0 || prevLng !== 0 ? distancia_metros(prevLat, prevLng, pos.lat, pos.lng) : Infinity;
        establecer_pin_mapa(pos.lat, pos.lng, { centrar: false, origen: 'manual_mapa' });
        void consultar_y_rellenar_direccion_desde_coordenadas(pos.lat, pos.lng, {
          forzarReemplazo: false,
          distanciaMovida: dist,
        });
      });
    } else {
      estado_publicar.marcador.setLatLng([latNum, lngNum]);
    }

    if (centrar) {
      estado_publicar.mapa.setView([latNum, lngNum], zoom);
    }
  }

  sincronizar_inputs_coordenadas();
  actualizar_texto_coordenadas();
}

function obtener_coordenadas_respaldo_zona() {
  const selectLocalidad = document.getElementById('localidad');
  const nombreLocalidad = selectLocalidad?.value
    ? selectLocalidad.options[selectLocalidad.selectedIndex]?.text || ''
    : '';
  const normLoc = normalizar_texto(nombreLocalidad);
  if (normLoc && COORDENADAS_LOCALIDADES[normLoc]) {
    const [latitud, longitud] = COORDENADAS_LOCALIDADES[normLoc];
    return { latitud, longitud };
  }

  const selectCiudad = document.getElementById('ciudad');
  const nombreCiudad = selectCiudad?.value
    ? selectCiudad.options[selectCiudad.selectedIndex]?.text || ''
    : '';
  const normCiudad = normalizar_texto(nombreCiudad);
  if (normCiudad) {
    const claveCiudad = Object.keys(COORDENADAS_CIUDADES).find((c) => normCiudad.includes(c));
    if (claveCiudad) {
      const [latitud, longitud] = COORDENADAS_CIUDADES[claveCiudad];
      return { latitud, longitud };
    }
  }

  const [latitud, longitud] = COORDENADAS_CIUDADES.bogota;
  return { latitud, longitud };
}

function restablecer_ubicacion_mapa() {
  estado_publicar.ultima_consulta_geocodificada = '';
  ocultar_sugerencia_direccion_mapa();

  const direccion = document.getElementById('direccion')?.value.trim() || '';
  if (direccion) {
    void geocodificar_direccion_actual({ silencioso: false });
    return;
  }

  const selectCiudad = document.getElementById('ciudad');
  if (selectCiudad?.value) {
    const respaldo = obtener_coordenadas_respaldo_zona();
    establecer_pin_mapa(respaldo.latitud, respaldo.longitud, {
      centrar: true,
      zoom: 14,
      origen: 'auto_direccion',
    });
    mostrar_notificacion('Ubicación restablecida al centro de la zona seleccionada.', 'info');
    return;
  }

  limpiar_pin_mapa();
}

async function asegurar_coordenadas_antes_de_publicar(payload) {
  if (payload.latitud !== 0 || payload.longitud !== 0) {
    return payload;
  }

  // Intentar geocodificar automáticamente la dirección antes de guardar (máx. 3.5 s para no bloquear)
  await Promise.race([
    geocodificar_direccion_actual({ silencioso: true }),
    new Promise((resolve) => globalThis.setTimeout(resolve, 3500)),
  ]);

  if (estado_publicar.ubicacion_mapa.latitud !== 0 || estado_publicar.ubicacion_mapa.longitud !== 0) {
    payload.latitud = estado_publicar.ubicacion_mapa.latitud;
    payload.longitud = estado_publicar.ubicacion_mapa.longitud;
    return payload;
  }

  // Respaldo garantizado según localidad o ciudad seleccionada para nunca guardar (0, 0)
  const respaldo = obtener_coordenadas_respaldo_zona();
  establecer_pin_mapa(respaldo.latitud, respaldo.longitud, {
    centrar: false,
    origen: 'auto_direccion',
  });
  payload.latitud = respaldo.latitud;
  payload.longitud = respaldo.longitud;
  return payload;
}

function limpiar_pin_mapa() {
  if (_abort_geocodificar) _abort_geocodificar.abort();
  if (_abort_reversa) _abort_reversa.abort();
  globalThis.clearTimeout(_timer_auto_geocodificar);
  globalThis.clearTimeout(_timer_auto_coordenadas);

  estado_publicar.ubicacion_mapa = { latitud: 0, longitud: 0 };
  estado_publicar.origen_pin = 'ninguno';
  estado_publicar.ultima_consulta_geocodificada = '';
  ocultar_sugerencia_direccion_mapa();

  if (estado_publicar.marcador && estado_publicar.mapa) {
    estado_publicar.mapa.removeLayer(estado_publicar.marcador);
    estado_publicar.marcador = null;
  }

  limpiar_error_campo('input_latitud_mapa', 'error_coordenadas_mapa');
  limpiar_error_campo('input_longitud_mapa', 'error_coordenadas_mapa');
  sincronizar_inputs_coordenadas(true);
  actualizar_texto_coordenadas();
}

function centrar_mapa_en_ciudad(nombreCiudad) {
  if (!estado_publicar.mapa || !nombreCiudad) return;
  const norm = normalizar_texto(nombreCiudad);
  const clave = Object.keys(COORDENADAS_CIUDADES).find((c) => norm.includes(c));
  if (clave) {
    estado_publicar.mapa.setView(COORDENADAS_CIUDADES[clave], 12);
  }
}

function centrar_mapa_en_localidad(nombreLocalidad) {
  if (!estado_publicar.mapa || !nombreLocalidad) return;
  const norm = normalizar_texto(nombreLocalidad);
  if (COORDENADAS_LOCALIDADES[norm]) {
    estado_publicar.mapa.setView(COORDENADAS_LOCALIDADES[norm], 14);
  }
}

function inicializar_mapa_publicacion() {
  const contenedor = document.getElementById('mapa_publicacion');
  if (!contenedor || typeof L === 'undefined') {
    if (contenedor) {
      contenedor.innerHTML = '<div style="display:flex;align-items:center;justify-content:center;height:100%;color:#6B7280;font-size:0.85rem;padding:1rem;text-align:center;">No se pudo cargar el mapa interactivo en este momento. Puedes continuar publicando con tu dirección.</div>';
    }
    return;
  }

  const mapa = L.map('mapa_publicacion').setView([4.653332, -74.083652], 6);
  L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}', {
    maxZoom: 19,
    attribution: 'Tiles © Esri',
  }).addTo(mapa);

  mapa.on('click', (e) => {
    const prevLat = estado_publicar.ubicacion_mapa.latitud;
    const prevLng = estado_publicar.ubicacion_mapa.longitud;
    const dist = prevLat !== 0 || prevLng !== 0 ? distancia_metros(prevLat, prevLng, e.latlng.lat, e.latlng.lng) : Infinity;

    establecer_pin_mapa(e.latlng.lat, e.latlng.lng, { centrar: false, origen: 'manual_mapa' });
    void consultar_y_rellenar_direccion_desde_coordenadas(e.latlng.lat, e.latlng.lng, {
      forzarReemplazo: false,
      distanciaMovida: dist,
    });
  });

  estado_publicar.mapa = mapa;
  globalThis.setTimeout(() => mapa.invalidateSize(), 250);
}

function seleccionar_ciudad_y_localidad_desde_mapa(ciudadDetectada, localidadesCandidatas = [], forzarCambio = false) {
  const selectCiudad = document.getElementById('ciudad');
  const selectLocalidad = document.getElementById('localidad');
  if (!selectCiudad) return;

  const normCiudad = normalizar_texto(ciudadDetectada);
  if (normCiudad && (!selectCiudad.value || forzarCambio)) {
    const opcionCiudad = Array.from(selectCiudad.options).find((opt) => {
      if (!opt.value) return false;
      const n = normalizar_texto(opt.text);
      return n === normCiudad || normCiudad.includes(n) || n.includes(normCiudad);
    });

    if (opcionCiudad && selectCiudad.value !== opcionCiudad.value) {
      selectCiudad.value = opcionCiudad.value;
      manejar_cambio_ciudad({ recentrarMapa: false });
    }
  }

  if (selectLocalidad && selectCiudad.value && (!selectLocalidad.value || forzarCambio)) {
    const candidatasNorm = localidadesCandidatas.map((c) => normalizar_texto(c)).filter(Boolean);
    if (candidatasNorm.length > 0) {
      const opcionLocalidad = Array.from(selectLocalidad.options).find((opt) => {
        if (!opt.value) return false;
        const n = normalizar_texto(opt.text);
        return candidatasNorm.some((c) => c === n || c.includes(n) || n.includes(c));
      });
      if (opcionLocalidad) {
        selectLocalidad.value = opcionLocalidad.value;
        limpiar_error_campo('localidad', 'error_localidad');
      }
    }
  }
}

function aplicar_direccion_detectada_en_formulario(datosDetectados) {
  if (!datosDetectados?.direccionBase) return;

  const dirBase = normalizar_formato_direccion_colombiana(datosDetectados.direccionBase);
  const complementoActual = document.getElementById('dir_complemento')?.value.trim() || '';
  const desglose = desglosar_direccion_para_asistente(dirBase);

  _sincronizando_internamente = true;
  try {
    seleccionar_ciudad_y_localidad_desde_mapa(
      datosDetectados.ciudadDetectada,
      datosDetectados.localidadesDetectadas,
      true
    );

    if (desglose) {
      cambiar_modo_direccion('asistente');
      const selTipo = document.getElementById('dir_tipo_via');
      const inVia = document.getElementById('dir_via_principal');
      const inCruce = document.getElementById('dir_numero_cruce');
      const inPlaca = document.getElementById('dir_placa');

      if (selTipo) selTipo.value = desglose.tipoVia;
      actualizar_visibilidad_campos_via();
      if (inVia) inVia.value = desglose.viaPrincipal;
      if (inCruce) inCruce.value = desglose.cruce;
      if (inPlaca) inPlaca.value = desglose.placa;
      sincronizar_direccion_asistente();
    } else {
      cambiar_modo_direccion('manual');
      const inputDireccion = document.getElementById('direccion');
      if (inputDireccion) {
        const completa = complementoActual ? `${dirBase}, ${complementoActual}` : dirBase;
        inputDireccion.value = completa.slice(0, 200);
        actualizar_contador_direccion();
      }
    }

    estado_publicar.origen_direccion = 'mapa';
    limpiar_error_campo('direccion', 'error_direccion');
    ocultar_sugerencia_direccion_mapa();
  } finally {
    _sincronizando_internamente = false;
  }
}

function aplicar_sugerencia_direccion_pendiente() {
  if (!estado_publicar.sugerencia_direccion_pendiente) return;
  aplicar_direccion_detectada_en_formulario(estado_publicar.sugerencia_direccion_pendiente);
  const { latitud, longitud } = estado_publicar.ubicacion_mapa;
  actualizar_texto_coordenadas(
    `Pin fijado (${latitud.toFixed(6)}, ${longitud.toFixed(6)}) y dirección actualizada.`
  );
  mostrar_notificacion('Dirección actualizada según el pin del mapa.', 'exito');
}

function tiene_direccion_minima_para_geocodificar() {
  if (estado_publicar.modo_direccion === 'asistente') {
    const tipo = document.getElementById('dir_tipo_via')?.value || 'Calle';
    if (es_tipo_via_especial(tipo)) {
      return (document.getElementById('dir_referencia_especial')?.value.trim() || '').length >= 4;
    }
    const via = document.getElementById('dir_via_principal')?.value.trim() || '';
    const cruce = document.getElementById('dir_numero_cruce')?.value.trim() || '';
    return via.length >= 1 && cruce.length >= 1;
  }
  const limpia = limpiar_complemento_para_geocodificar(document.getElementById('direccion')?.value || '');
  return limpia.length >= 6;
}

function programar_geocodificacion_automatica() {
  if (_sincronizando_internamente) return;
  globalThis.clearTimeout(_timer_auto_geocodificar);

  if (!tiene_direccion_minima_para_geocodificar()) return;

  _timer_auto_geocodificar = globalThis.setTimeout(() => {
    void geocodificar_direccion_actual({ silencioso: true });
  }, 850);
}

async function geocodificar_con_arcgis(consulta, tieneDireccion, signal) {
  const url =
    `https://geocode.arcgis.com/arcgis/rest/services/World/GeocodeServer/findAddressCandidates` +
    `?f=json&maxLocations=1&countryCode=COL&outFields=Addr_type,Match_addr&SingleLine=${encodeURIComponent(consulta)}`;
  const resp = await fetch(url, { signal });
  if (!resp.ok) return null;
  const data = await resp.json();
  const candidato = data?.candidates?.[0];
  if (!candidato || typeof candidato.location?.y !== 'number' || typeof candidato.location?.x !== 'number') {
    return null;
  }

  const tipoAddr = candidato.attributes?.Addr_type || '';
  if (tieneDireccion && (candidato.score < 75 || /^(Country|State|Admin|Locality)$/i.test(tipoAddr))) {
    return null;
  }

  return { lat: candidato.location.y, lng: candidato.location.x };
}

async function geocodificar_con_nominatim(consultas, signal) {
  for (const consulta of consultas) {
    if (!consulta) continue;
    const url = `https://nominatim.openstreetmap.org/search?format=jsonv2&countrycodes=co&limit=1&q=${encodeURIComponent(consulta)}`;
    const resp = await fetch(url, { signal });
    if (!resp.ok) continue;
    const resultados = await resp.json();
    if (Array.isArray(resultados) && resultados.length > 0) {
      return {
        lat: Number.parseFloat(resultados[0].lat),
        lng: Number.parseFloat(resultados[0].lon),
      };
    }
  }
  return null;
}

async function geocodificar_direccion_actual(opciones = {}) {
  const silencioso = Boolean(opciones.silencioso);
  const direccionRaw = document.getElementById('direccion')?.value.trim() || '';
  const direccionLimpia = limpiar_complemento_para_geocodificar(direccionRaw);

  const selectCiudad = document.getElementById('ciudad');
  const ciudad = selectCiudad?.value ? selectCiudad.options[selectCiudad.selectedIndex]?.text : '';
  const selectLocalidad = document.getElementById('localidad');
  const localidad = selectLocalidad?.value ? selectLocalidad.options[selectLocalidad.selectedIndex]?.text : '';

  if (!direccionLimpia && !ciudad) {
    if (!silencioso) {
      mostrar_notificacion('Selecciona una ciudad o escribe la dirección antes de buscar en el mapa.', 'info');
    }
    return;
  }

  const consulta = [direccionLimpia, localidad, ciudad, 'Colombia'].filter(Boolean).join(', ');
  const consultaNorm = normalizar_texto(consulta);
  if (
    silencioso &&
    consultaNorm === estado_publicar.ultima_consulta_geocodificada &&
    (estado_publicar.ubicacion_mapa.latitud !== 0 || estado_publicar.ubicacion_mapa.longitud !== 0)
  ) {
    return;
  }

  if (_abort_geocodificar) _abort_geocodificar.abort();
  _abort_geocodificar = new AbortController();
  const { signal } = _abort_geocodificar;

  const boton = document.getElementById('boton_geocodificar_direccion');
  if (boton && !silencioso) {
    boton.disabled = true;
    boton.textContent = 'Buscando...';
  }
  if (direccionLimpia) {
    actualizar_texto_coordenadas('Buscando ubicación aproximada en el mapa...');
  }

  try {
    let punto = await geocodificar_con_arcgis(consulta, Boolean(direccionLimpia), signal);

    if (!punto) {
      const sinNumeral = direccionLimpia ? direccionLimpia.replace(/#/g, ' ').replace(/\s+/g, ' ').trim() : '';
      const consultasNom = [
        consulta,
        sinNumeral ? [sinNumeral, localidad, ciudad, 'Colombia'].filter(Boolean).join(', ') : '',
      ];
      punto = await geocodificar_con_nominatim(consultasNom, signal);
    }

    if (!punto || Number.isNaN(punto.lat) || Number.isNaN(punto.lng)) {
      actualizar_texto_coordenadas(
        'No se encontró la dirección exacta automáticamente. Puedes marcar el pin en el mapa (opcional).'
      );
      if (!silencioso) {
        mostrar_notificacion('No encontramos la dirección exacta. Haz clic en el mapa si deseas fijar el pin.', 'info');
        if (localidad) centrar_mapa_en_localidad(localidad);
        else if (ciudad) centrar_mapa_en_ciudad(ciudad);
      }
      return;
    }

    estado_publicar.ultima_consulta_geocodificada = consultaNorm;
    ocultar_sugerencia_direccion_mapa();
    establecer_pin_mapa(punto.lat, punto.lng, {
      centrar: true,
      zoom: direccionLimpia ? 16 : 13,
      origen: 'auto_direccion',
    });

    if (!silencioso) {
      mostrar_notificacion('Ubicación encontrada en el mapa. Verifica si coincide o arrastra el pin para corregirla.', 'exito');
    }
  } catch (error) {
    if (error?.name === 'AbortError') return;
    console.warn('Error geocodificando dirección:', error);
    actualizar_texto_coordenadas();
    if (!silencioso) {
      mostrar_notificacion('No se pudo buscar automáticamente. Haz clic en el mapa o ingresa coordenadas.', 'info');
    }
  } finally {
    if (boton && !silencioso) {
      boton.disabled = false;
      boton.textContent = 'Ubicar dirección en el mapa';
    }
  }
}

async function geocodificar_reversa_arcgis(lat, lng, signal) {
  const url =
    `https://geocode.arcgis.com/arcgis/rest/services/World/GeocodeServer/reverseGeocode` +
    `?f=json&langCode=es&location=${encodeURIComponent(`${lng},${lat}`)}`;
  const resp = await fetch(url, { signal });
  if (!resp.ok) return null;
  const data = await resp.json();
  const addr = data?.address;
  if (!addr) return null;

  const baseRaw = addr.Address || addr.ShortLabel || '';
  const direccionBase = normalizar_formato_direccion_colombiana(baseRaw.split(',')[0]);
  return {
    direccionBase,
    ciudadDetectada: addr.City || addr.Subregion || '',
    localidadesDetectadas: [addr.District, addr.Neighborhood].filter(Boolean),
  };
}

async function geocodificar_reversa_nominatim(lat, lng, signal) {
  const url =
    `https://nominatim.openstreetmap.org/reverse?format=jsonv2&addressdetails=1&accept-language=es` +
    `&lat=${encodeURIComponent(lat)}&lon=${encodeURIComponent(lng)}`;
  const resp = await fetch(url, { signal });
  if (!resp.ok) return null;
  const data = await resp.json();
  const addr = data?.address;
  if (!addr) return null;

  const via = addr.road || addr.pedestrian || addr.residential || '';
  const numero = addr.house_number || '';
  const baseRaw = via ? (numero ? `${via} # ${numero}` : via) : (data.name || '');

  return {
    direccionBase: normalizar_formato_direccion_colombiana(baseRaw),
    ciudadDetectada: addr.city || addr.town || addr.municipality || addr.state_district || '',
    localidadesDetectadas: [addr.city_district, addr.suburb, addr.quarter, addr.neighbourhood].filter(Boolean),
  };
}

async function consultar_y_rellenar_direccion_desde_coordenadas(lat, lng, opciones = {}) {
  const forzarReemplazo = Boolean(opciones.forzarReemplazo);
  const distanciaMovida = opciones.distanciaMovida ?? Infinity;

  if (_abort_reversa) _abort_reversa.abort();
  _abort_reversa = new AbortController();
  const { signal } = _abort_reversa;

  actualizar_texto_coordenadas(
    `Consultando dirección para las coordenadas (${lat.toFixed(6)}, ${lng.toFixed(6)})...`
  );

  try {
    let datos = await geocodificar_reversa_arcgis(lat, lng, signal);
    if (!datos || !datos.direccionBase) {
      const respaldo = await geocodificar_reversa_nominatim(lat, lng, signal);
      if (respaldo) {
        datos = {
          direccionBase: respaldo.direccionBase || datos?.direccionBase || '',
          ciudadDetectada: datos?.ciudadDetectada || respaldo.ciudadDetectada || '',
          localidadesDetectadas: [
            ...(datos?.localidadesDetectadas || []),
            ...(respaldo.localidadesDetectadas || []),
          ],
        };
      }
    }

    if (!datos || !datos.direccionBase) {
      actualizar_texto_coordenadas(
        `Pin fijado en Latitud: ${lat.toFixed(6)}, Longitud: ${longitud_fija(lng)}. No se encontró dirección exacta para rellenar automáticamente.`
      );
      return;
    }

    const direccionActual = document.getElementById('direccion')?.value.trim() || '';
    const debeAutoRellenar =
      forzarReemplazo ||
      !direccionActual ||
      estado_publicar.origen_direccion === 'mapa' ||
      distanciaMovida > 150;

    if (debeAutoRellenar) {
      aplicar_direccion_detectada_en_formulario(datos);
      actualizar_texto_coordenadas(
        `Coordenadas fijadas (${lat.toFixed(6)}, ${lng.toFixed(6)}) y dirección rellenada automáticamente.`
      );
      if (forzarReemplazo) {
        mostrar_notificacion('Coordenadas ubicadas y dirección completada.', 'exito');
      }
    } else {
      seleccionar_ciudad_y_localidad_desde_mapa(datos.ciudadDetectada, datos.localidadesDetectadas, false);
      mostrar_sugerencia_direccion_mapa(datos);
      actualizar_texto_coordenadas(
        `Ubicación ajustada (${lat.toFixed(6)}, ${lng.toFixed(6)}). Se conservó tu dirección escrita.`
      );
    }
  } catch (error) {
    if (error?.name === 'AbortError') return;
    console.warn('Error en geocodificación inversa:', error);
    actualizar_texto_coordenadas();
  }
}

function longitud_fija(lng) {
  return Number(lng).toFixed(6);
}

function intentar_autocompletar_par_pegado(input) {
  const valor = input?.value.trim() || '';
  const match = valor.match(/^\s*(-?\d+(?:[.,]\d+)?)\s*[,;\s]\s*(-?\d+(?:[.,]\d+)?)\s*$/);
  if (!match) return false;

  const inputLat = document.getElementById('input_latitud_mapa');
  const inputLng = document.getElementById('input_longitud_mapa');
  if (!inputLat || !inputLng) return false;

  inputLat.value = match[1].replace(',', '.');
  inputLng.value = match[2].replace(',', '.');
  return true;
}

function leer_y_validar_inputs_coordenadas() {
  const rawLat = document.getElementById('input_latitud_mapa')?.value.trim() || '';
  const rawLng = document.getElementById('input_longitud_mapa')?.value.trim() || '';

  if (!rawLat && !rawLng) {
    return { vacio: true, valido: true, latitud: 0, longitud: 0 };
  }

  const lat = parsear_coordenada_texto(rawLat);
  const lng = parsear_coordenada_texto(rawLng);

  if (
    lat === null ||
    lng === null ||
    Number.isNaN(lat) ||
    Number.isNaN(lng) ||
    lat < -90 ||
    lat > 90 ||
    lng < -180 ||
    lng > 180
  ) {
    return { vacio: false, valido: false, latitud: 0, longitud: 0 };
  }

  return { vacio: false, valido: true, latitud: Number(lat.toFixed(6)), longitud: Number(lng.toFixed(6)) };
}

async function aplicar_coordenadas_manuales(forzarReemplazo = true) {
  limpiar_error_campo('input_latitud_mapa', 'error_coordenadas_mapa');
  limpiar_error_campo('input_longitud_mapa', 'error_coordenadas_mapa');

  const resultado = leer_y_validar_inputs_coordenadas();
  if (resultado.vacio) {
    if (forzarReemplazo) {
      limpiar_pin_mapa();
      mostrar_notificacion('Ingresa latitud y longitud para ubicar en el mapa, o deja ambos vacíos si no deseas usar coordenadas.', 'info');
    }
    return;
  }

  if (!resultado.valido) {
    if (forzarReemplazo) {
      mostrar_error_campo(
        'input_latitud_mapa',
        'error_coordenadas_mapa',
        'Ingresa latitud (-90 a 90) y longitud (-180 a 180) válidas, o pulsa "Quitar pin".'
      );
      document.getElementById('input_longitud_mapa')?.classList.add('campo_invalido');
    }
    return;
  }

  if (resultado.latitud === 0 && resultado.longitud === 0) {
    limpiar_pin_mapa();
    return;
  }

  establecer_pin_mapa(resultado.latitud, resultado.longitud, {
    centrar: true,
    zoom: 16,
    origen: 'manual_mapa',
  });
  await consultar_y_rellenar_direccion_desde_coordenadas(resultado.latitud, resultado.longitud, {
    forzarReemplazo,
    distanciaMovida: Infinity,
  });
}

function manejar_input_coordenadas(evento) {
  if (_sincronizando_internamente) return;
  limpiar_error_campo('input_latitud_mapa', 'error_coordenadas_mapa');
  limpiar_error_campo('input_longitud_mapa', 'error_coordenadas_mapa');

  const esParPegado = intentar_autocompletar_par_pegado(evento?.target);
  globalThis.clearTimeout(_timer_auto_coordenadas);

  const res = leer_y_validar_inputs_coordenadas();
  if (res.vacio) {
    if (estado_publicar.ubicacion_mapa.latitud !== 0 || estado_publicar.ubicacion_mapa.longitud !== 0) {
      limpiar_pin_mapa();
    }
    return;
  }

  if (!res.valido || (res.latitud === 0 && res.longitud === 0)) return;

  _timer_auto_coordenadas = globalThis.setTimeout(
    () => {
      void aplicar_coordenadas_manuales(true);
    },
    esParPegado ? 150 : 750
  );
}

/* ──────────────────────────────────────────────────────
   4. CASCADA CIUDAD → LOCALIDAD
   ────────────────────────────────────────────────────── */
function manejar_cambio_ciudad(opciones = {}) {
  const recentrarMapa = opciones?.recentrarMapa !== false;
  const select_ciudad = document.getElementById('ciudad');
  const contenedor_localidad = document.getElementById('contenedor_localidad');
  const select_localidad = document.getElementById('localidad');
  if (!select_ciudad || !contenedor_localidad || !select_localidad) return;

  limpiar_error_campo('ciudad', 'error_ciudad');
  limpiar_error_campo('localidad', 'error_localidad');

  const idCiudad = Number.parseInt(select_ciudad.value, 10);
  const nombreCiudad = select_ciudad.value ? select_ciudad.options[select_ciudad.selectedIndex]?.text : '';
  select_localidad.innerHTML = '<option value="" disabled selected>Selecciona localidad</option>';

  if (!idCiudad) {
    contenedor_localidad.classList.add('oculto');
    return;
  }

  const localidades_de_la_ciudad = estado_publicar.catalogo_localidades.filter(
    (l) => Number(l.idCiudad) === idCiudad
  );

  localidades_de_la_ciudad.forEach((l) => select_localidad.add(new Option(l.nombre, l.idLocalidad)));

  if (localidades_de_la_ciudad.length === 1) {
    select_localidad.value = String(localidades_de_la_ciudad[0].idLocalidad);
    contenedor_localidad.classList.add('oculto');
  } else {
    contenedor_localidad.classList.remove('oculto');
  }

  if (recentrarMapa && estado_publicar.ubicacion_mapa.latitud === 0 && estado_publicar.ubicacion_mapa.longitud === 0) {
    centrar_mapa_en_ciudad(nombreCiudad);
  }
  if (!_sincronizando_internamente) {
    programar_geocodificacion_automatica();
  }
}

function manejar_cambio_localidad() {
  limpiar_error_campo('localidad', 'error_localidad');
  const select_localidad = document.getElementById('localidad');
  const nombreLocalidad = select_localidad?.value
    ? select_localidad.options[select_localidad.selectedIndex]?.text
    : '';

  if (
    nombreLocalidad &&
    estado_publicar.ubicacion_mapa.latitud === 0 &&
    estado_publicar.ubicacion_mapa.longitud === 0
  ) {
    centrar_mapa_en_localidad(nombreLocalidad);
  }
  if (!_sincronizando_internamente) {
    programar_geocodificacion_automatica();
  }
}

/* ──────────────────────────────────────────────────────
   5. SISTEMA MEJORADO DE CARACTERÍSTICAS Y AMENIDADES
   ────────────────────────────────────────────────────── */
function clasificar_caracteristica(nombre) {
  const n = normalizar_texto(nombre);
  if (/piscina|jardin|terraza|balcon|bbq|asador|zona verde|patio|cancha|parque|infantil/.test(n)) {
    return 'Exteriores y recreación';
  }
  if (/parqueadero|garaje|bicicletero|carro|moto|estacionamiento|ascensor|deposito|bodega/.test(n)) {
    return 'Parqueadero y movilidad';
  }
  if (/seguridad|vigilancia|porteria|camara|citofono|concierge|alarma|circuito|cerradura/.test(n)) {
    return 'Seguridad y acceso';
  }
  if (/amoblado|aire|calentador|chimenea|cocina|estudio|lavanderia|internet|wifi|closets|jacuzzi|sauna|gimnasio|salon/.test(n)) {
    return 'Comodidades e interior';
  }
  return 'Otras características';
}

function alternar_amenidad(id) {
  const numId = Number(id);
  if (estado_publicar.caracteristicas_seleccionadas.has(numId)) {
    estado_publicar.caracteristicas_seleccionadas.delete(numId);
  } else {
    estado_publicar.caracteristicas_seleccionadas.add(numId);
  }
  renderizar_amenidades();
}

function quitar_nueva_caracteristica(indice) {
  estado_publicar.nuevas_caracteristicas.splice(indice, 1);
  renderizar_amenidades();
}

function limpiar_todas_amenidades() {
  estado_publicar.caracteristicas_seleccionadas.clear();
  estado_publicar.nuevas_caracteristicas = [];
  renderizar_amenidades();
}

function agregar_amenidad_personalizada() {
  const input = document.getElementById('input_nueva_amenidad');
  if (!input) return;

  const nombre = input.value.trim();
  if (!nombre) return;

  if (nombre.length < 2) {
    mostrar_notificacion('Escribe al menos 2 caracteres para la característica.', 'info');
    input.focus();
    return;
  }

  if (nombre.length > 100) {
    mostrar_notificacion('El nombre de la característica no puede superar los 100 caracteres.', 'error');
    input.focus();
    return;
  }

  const clave = normalizar_texto(nombre);

  // Si ya existe en el catálogo de la BD, seleccionarla directamente sin duplicar
  const existente = estado_publicar.caracteristicas_disponibles.find(
    (c) => normalizar_texto(c.nombre) === clave
  );
  if (existente) {
    estado_publicar.caracteristicas_seleccionadas.add(Number(existente.idCaracteristica));
    input.value = '';
    renderizar_amenidades();
    mostrar_notificacion(`"${existente.nombre}" ya existía en el catálogo y fue seleccionada.`, 'info');
    return;
  }

  const yaAgregada = estado_publicar.nuevas_caracteristicas.some(
    (c) => normalizar_texto(c) === clave
  );
  if (yaAgregada) {
    mostrar_notificacion('Esa característica ya está agregada a tu lista.', 'info');
    input.value = '';
    return;
  }

  const capitalizada = nombre.charAt(0).toUpperCase() + nombre.slice(1);
  estado_publicar.nuevas_caracteristicas.push(capitalizada);
  input.value = '';
  renderizar_amenidades();
}

function renderizar_bandeja_amenidades() {
  const contadorEl = document.getElementById('contador_amenidades');
  const btnLimpiar = document.getElementById('boton_limpiar_amenidades');
  const listaChips = document.getElementById('lista_chips_seleccionados');
  if (!contadorEl || !listaChips) return;

  const seleccionadasCatalogo = estado_publicar.caracteristicas_disponibles.filter((c) =>
    estado_publicar.caracteristicas_seleccionadas.has(Number(c.idCaracteristica))
  );
  const total = seleccionadasCatalogo.length + estado_publicar.nuevas_caracteristicas.length;

  contadorEl.textContent =
    total === 1 ? '1 característica seleccionada' : `${total} características seleccionadas`;

  if (btnLimpiar) btnLimpiar.classList.toggle('oculto', total === 0);

  if (total === 0) {
    listaChips.innerHTML = '<span style="font-size:0.75rem;color:#9CA3AF;">Selecciona características del catálogo o añade una personalizada.</span>';
    return;
  }

  const chipsCatalogo = seleccionadasCatalogo.map(
    (c) => `
      <span class="chip_seleccionado">
        ${escapar_html(c.nombre)}
        <button type="button" class="chip_seleccionado__quitar" data-quitar-carac-id="${c.idCaracteristica}" aria-label="Quitar ${escapar_html(c.nombre)}">✕</button>
      </span>
    `
  );

  const chipsNuevas = estado_publicar.nuevas_caracteristicas.map(
    (nombre, idx) => `
      <span class="chip_seleccionado chip_seleccionado--nueva">
        + ${escapar_html(nombre)}
        <button type="button" class="chip_seleccionado__quitar" data-quitar-carac-nueva="${idx}" aria-label="Quitar ${escapar_html(nombre)}">✕</button>
      </span>
    `
  );

  listaChips.innerHTML = [...chipsCatalogo, ...chipsNuevas].join('');
}

function renderizar_amenidades() {
  renderizar_bandeja_amenidades();

  const contenedor = document.getElementById('grupo_amenidades');
  if (!contenedor) return;

  const termino = normalizar_texto(estado_publicar.busqueda_amenidades);
  const filtradas = estado_publicar.caracteristicas_disponibles.filter(
    (c) => !termino || normalizar_texto(c.nombre).includes(termino)
  );

  if (estado_publicar.caracteristicas_disponibles.length === 0) {
    contenedor.innerHTML = '<p style="font-size:0.85rem;color:#9CA3AF;">No hay características en el catálogo todavía. Puedes añadir nuevas arriba.</p>';
    return;
  }

  if (filtradas.length === 0) {
    contenedor.innerHTML = '<p style="font-size:0.85rem;color:#9CA3AF;">No se encontraron coincidencias en el catálogo. Puedes añadirla con el botón "+ Añadir".</p>';
    return;
  }

  const ordenCategorias = [
    'Exteriores y recreación',
    'Comodidades e interior',
    'Parqueadero y movilidad',
    'Seguridad y acceso',
    'Otras características',
  ];

  const grupos = new Map();
  ordenCategorias.forEach((cat) => grupos.set(cat, []));

  filtradas.forEach((c) => {
    const cat = clasificar_caracteristica(c.nombre);
    grupos.get(cat).push(c);
  });

  const html = [];
  grupos.forEach((items, categoria) => {
    if (items.length === 0) return;
    html.push(`
      <div class="categoria_amenidades">
        <p class="categoria_amenidades__titulo">${escapar_html(categoria)}</p>
        <div class="grupo_amenidades">
          ${items
            .map((c) => {
              const id = Number(c.idCaracteristica);
              const activo = estado_publicar.caracteristicas_seleccionadas.has(id);
              return `
                <button
                  type="button"
                  class="chip_amenidad ${activo ? 'chip_amenidad--seleccionado' : ''}"
                  data-toggle-carac="${id}"
                  aria-pressed="${activo}"
                >
                  ${activo ? '<span class="chip_amenidad__icono_check">✓</span>' : ''}
                  ${escapar_html(c.nombre)}
                </button>
              `;
            })
            .join('')}
        </div>
      </div>
    `);
  });

  contenedor.innerHTML = html.join('');
}

/* ──────────────────────────────────────────────────────
   6. FOTOGRAFÍAS (ARRASTRAR, PORTAPAPELES Y URL)
   ────────────────────────────────────────────────────── */
const TAMANO_MAX_FOTO_BYTES = 10 * 1024 * 1024; // 10 MB
const EXTENSIONES_IMAGEN_PERMITIDAS = ['jpg', 'jpeg', 'png', 'webp'];
const MIMES_IMAGEN_PERMITIDOS = ['image/jpeg', 'image/jpg', 'image/png', 'image/webp'];
const EXTENSIONES_DOCUMENTO_PERMITIDAS = ['pdf', 'jpg', 'jpeg', 'png'];
const MIMES_DOCUMENTO_PERMITIDOS = ['application/pdf', 'image/jpeg', 'image/jpg', 'image/png'];

function validar_url_imagen(urlRaw) {
  const url = String(urlRaw || '').trim();
  if (!url) {
    return { valida: false, error: 'Ingresa una URL de imagen.' };
  }
  if (url.length > 255) {
    return { valida: false, error: 'La URL no puede superar los 255 caracteres.' };
  }

  let parsed;
  try {
    parsed = new URL(url);
  } catch {
    return { valida: false, error: 'Ingresa una URL válida (ej. https://ejemplo.com/foto.jpg).' };
  }

  if (parsed.protocol !== 'http:' && parsed.protocol !== 'https:') {
    return { valida: false, error: 'La URL debe comenzar por http:// o https://.' };
  }

  if (estado_publicar.fotos_seleccionadas.includes(url)) {
    return { valida: false, error: 'Esta fotografía ya fue agregada.' };
  }

  return { valida: true, url };
}

function agregar_foto_por_url() {
  const input = document.getElementById('input_url_foto');
  if (!input) return;

  limpiar_error_campo('input_url_foto', 'error_url_foto');
  const validacion = validar_url_imagen(input.value);

  if (!validacion.valida) {
    mostrar_error_campo('input_url_foto', 'error_url_foto', validacion.error);
    input.focus();
    return;
  }

  estado_publicar.fotos_seleccionadas.push(validacion.url);
  input.value = '';
  renderizar_galeria_fotos();
}

function mostrar_exito_subida_fotos(mensaje) {
  const caja = document.getElementById('aviso_exito_subida_fotos');
  const texto = document.getElementById('texto_exito_subida_fotos');
  if (!caja || !texto) return;

  texto.textContent = mensaje;
  caja.classList.remove('oculto');
}

function ocultar_exito_subida_fotos() {
  document.getElementById('aviso_exito_subida_fotos')?.classList.add('oculto');
}

async function copiar_link_portapapeles(url) {
  if (!url) return;
  try {
    await navigator.clipboard.writeText(url);
    mostrar_notificacion('Link de la imagen copiado al portapapeles.', 'exito');
  } catch {
    const inputUrl = document.getElementById('input_url_foto');
    if (inputUrl) {
      inputUrl.value = url;
      inputUrl.select();
    }
    mostrar_notificacion('Link colocado en el campo de URL para copiar.', 'info');
  }
}

function actualizar_estado_subida_fotos(mensaje = '') {
  const contenedor = document.getElementById('estado_subida_fotos');
  const texto = document.getElementById('texto_estado_subida_fotos');
  if (!contenedor || !texto) return;

  if (estado_publicar.subiendo_fotos > 0) {
    texto.textContent = mensaje || 'Subiendo imagen y generando enlace...';
    contenedor.classList.remove('oculto');
  } else {
    contenedor.classList.add('oculto');
  }
}

async function subir_archivo_imagen_al_servidor(archivo) {
  const token = localStorage.getItem('token');
  if (!token) {
    cerrar_sesion_publicar();
    return null;
  }

  const extension = (archivo.type?.split('/')[1] || 'png').replace(/[^a-z0-9]/gi, '') || 'png';
  const nombreArchivo =
    archivo.name && archivo.name.trim() ? archivo.name : `imagen_${Date.now()}.${extension}`;

  const formData = new FormData();
  formData.append('archivo', archivo, nombreArchivo);

  const respuesta = await fetch(`${API_URL}/Imagen/subir`, {
    method: 'POST',
    headers: {
      Authorization: `Bearer ${token}`,
    },
    body: formData,
  });

  if (respuesta.status === 401) {
    cerrar_sesion_publicar();
    return null;
  }

  const cuerpoTexto = await respuesta.text();
  let datos = null;
  try {
    datos = JSON.parse(cuerpoTexto);
  } catch {
    datos = null;
  }

  if (!respuesta.ok) {
    throw new Error(datos?.message || cuerpoTexto || 'No se pudo subir la imagen.');
  }

  if (!datos?.url) {
    throw new Error('El servidor no devolvió un enlace para la imagen.');
  }

  return datos.url;
}

async function procesar_archivos_imagen(archivos) {
  const lista = Array.from(archivos || []).filter(Boolean);
  if (lista.length === 0) return;

  limpiar_error_campo('input_url_foto', 'error_url_foto');

  const validos = [];
  for (const archivo of lista) {
    const ext = archivo.name && archivo.name.includes('.') ? (archivo.name.split('.').pop() || '').toLowerCase() : '';
    const mime = (archivo.type || '').toLowerCase();
    if ((ext && !EXTENSIONES_IMAGEN_PERMITIDAS.includes(ext)) || !MIMES_IMAGEN_PERMITIDOS.includes(mime)) {
      mostrar_error_campo(
        'input_url_foto',
        'error_url_foto',
        `"${archivo.name || 'Archivo'}" no tiene un formato permitido. Usa JPG, JPEG, PNG o WEBP.`
      );
      continue;
    }
    if (archivo.size > TAMANO_MAX_FOTO_BYTES) {
      mostrar_error_campo('input_url_foto', 'error_url_foto', `"${archivo.name}" supera el límite de 10 MB.`);
      continue;
    }
    validos.push(archivo);
  }

  if (validos.length === 0) return;

  ocultar_exito_subida_fotos();
  estado_publicar.subiendo_fotos += validos.length;
  let subidasExitosas = 0;

  try {
    for (let i = 0; i < validos.length; i++) {
      const etiqueta =
        validos.length === 1
          ? 'Subiendo imagen...'
          : `Subiendo imagen ${i + 1} de ${validos.length}...`;
      actualizar_estado_subida_fotos(etiqueta);

      try {
        const urlGenerada = await subir_archivo_imagen_al_servidor(validos[i]);
        if (urlGenerada && !estado_publicar.fotos_seleccionadas.includes(urlGenerada)) {
          estado_publicar.fotos_seleccionadas.push(urlGenerada);
          renderizar_galeria_fotos();
          subidasExitosas++;
        }
      } catch (error) {
        mostrar_error_campo(
          'input_url_foto',
          'error_url_foto',
          error?.message || 'Error al subir la imagen.'
        );
        mostrar_notificacion(error?.message || 'No se pudo subir la imagen.', 'error');
      } finally {
        estado_publicar.subiendo_fotos = Math.max(0, estado_publicar.subiendo_fotos - 1);
      }
    }
  } finally {
    actualizar_estado_subida_fotos();
  }

  if (subidasExitosas > 0) {
    const msg =
      subidasExitosas === 1
        ? '¡La imagen se subió con éxito!'
        : subidasExitosas === validos.length
          ? '¡Todas las imágenes se subieron con éxito!'
          : `Se subieron ${subidasExitosas} de ${validos.length} imágenes con éxito.`;
    mostrar_exito_subida_fotos(msg);
    mostrar_notificacion(msg, 'exito');
  }
}

function manejar_drop_fotos(evento) {
  evento.preventDefault();
  evento.stopPropagation();
  document.getElementById('zona_carga_fotos')?.classList.remove('zona_carga--arrastrando');

  const dt = evento.dataTransfer;
  if (!dt) return;

  if (dt.files && dt.files.length > 0) {
    void procesar_archivos_imagen(dt.files);
    return;
  }

  const urlArrastrada = (dt.getData('text/uri-list') || dt.getData('text/plain') || '').split('\n')[0].trim();
  if (urlArrastrada) {
    limpiar_error_campo('input_url_foto', 'error_url_foto');
    const validacion = validar_url_imagen(urlArrastrada);
    if (validacion.valida) {
      estado_publicar.fotos_seleccionadas.push(validacion.url);
      mostrar_exito_subida_fotos('¡La imagen se agregó con éxito!');
      renderizar_galeria_fotos();
      mostrar_notificacion('Imagen agregada con éxito.', 'exito');
    } else {
      mostrar_error_campo('input_url_foto', 'error_url_foto', validacion.error);
    }
  }
}

function manejar_pegado_portapapeles_evento(evento) {
  const items = Array.from(evento.clipboardData?.items || []);
  const archivosImagen = items
    .filter((item) => item.kind === 'file' && MIMES_IMAGEN_PERMITIDOS.includes((item.type || '').toLowerCase()))
    .map((item) => item.getAsFile())
    .filter(Boolean);

  if (archivosImagen.length > 0) {
    evento.preventDefault();
    void procesar_archivos_imagen(archivosImagen);
    return;
  }

  // Si el foco está en la zona de carga y pega un link directo
  const zona = document.getElementById('zona_carga_fotos');
  if (zona && (document.activeElement === zona || zona.contains(document.activeElement))) {
    const texto = evento.clipboardData?.getData('text/plain')?.trim() || '';
    if (/^https?:\/\//i.test(texto)) {
      evento.preventDefault();
      limpiar_error_campo('input_url_foto', 'error_url_foto');
      const validacion = validar_url_imagen(texto);
      if (validacion.valida) {
        estado_publicar.fotos_seleccionadas.push(validacion.url);
        mostrar_exito_subida_fotos('¡La imagen se agregó con éxito!');
        renderizar_galeria_fotos();
        mostrar_notificacion('Enlace pegado desde el portapapeles.', 'exito');
      } else {
        mostrar_error_campo('input_url_foto', 'error_url_foto', validacion.error);
      }
    }
  }
}

async function pegar_desde_boton_portapapeles() {
  limpiar_error_campo('input_url_foto', 'error_url_foto');

  if (navigator.clipboard?.read) {
    try {
      const items = await navigator.clipboard.read();
      const archivos = [];

      for (const item of items) {
        const tipoImagen = item.types.find((t) => MIMES_IMAGEN_PERMITIDOS.includes(t.toLowerCase()));
        if (tipoImagen) {
          const blob = await item.getType(tipoImagen);
          const ext = tipoImagen.split('/')[1] || 'png';
          archivos.push(new File([blob], `portapapeles_${Date.now()}.${ext}`, { type: tipoImagen }));
        }
      }

      if (archivos.length > 0) {
        await procesar_archivos_imagen(archivos);
        return;
      }
    } catch {
      // Si el navegador solicita permiso o bloquea clipboard.read(), intentamos leer texto o indicamos Ctrl+V
    }
  }

  if (navigator.clipboard?.readText) {
    try {
      const texto = (await navigator.clipboard.readText()).trim();
      if (/^https?:\/\//i.test(texto)) {
        const validacion = validar_url_imagen(texto);
        if (validacion.valida) {
          estado_publicar.fotos_seleccionadas.push(validacion.url);
          mostrar_exito_subida_fotos('¡La imagen se agregó con éxito!');
          renderizar_galeria_fotos();
          mostrar_notificacion('Enlace agregado desde el portapapeles.', 'exito');
          return;
        }
        mostrar_error_campo('input_url_foto', 'error_url_foto', validacion.error);
        return;
      }
    } catch {
      // Continuar al aviso de Ctrl+V
    }
  }

  document.getElementById('zona_carga_fotos')?.focus();
  mostrar_notificacion('Copia una imagen y presiona Ctrl + V en esta página para subirla.', 'info');
}

function eliminar_foto(indice) {
  estado_publicar.fotos_seleccionadas.splice(indice, 1);
  if (estado_publicar.fotos_seleccionadas.length === 0) {
    ocultar_exito_subida_fotos();
  }
  renderizar_galeria_fotos();
}

function establecer_portada_foto(indice) {
  if (indice <= 0 || indice >= estado_publicar.fotos_seleccionadas.length) return;
  const [elegida] = estado_publicar.fotos_seleccionadas.splice(indice, 1);
  estado_publicar.fotos_seleccionadas.unshift(elegida);
  renderizar_galeria_fotos();
}

function renderizar_galeria_fotos() {
  const galeria = document.getElementById('galeria_fotos');
  if (!galeria) return;

  galeria.innerHTML = estado_publicar.fotos_seleccionadas
    .map(
      (url, idx) => `
    <li class="galeria_fotos__miniatura">
      <img src="${escapar_html(url)}" alt="Foto ${idx + 1}" class="galeria_fotos__imagen" />
      ${idx === 0 ? '<span class="galeria_fotos__etiqueta_principal">Portada</span>' : ''}
      <div class="galeria_fotos__superposicion">
        ${
          idx > 0
            ? `<button type="button" class="galeria_fotos__boton_portada" data-portada-foto="${idx}">Portada</button>`
            : ''
        }
        <button type="button" class="galeria_fotos__boton_copiar" data-copiar-link-foto="${idx}" title="Copiar link de esta foto">Link</button>
        <button type="button" class="galeria_fotos__boton_eliminar" data-eliminar-foto="${idx}" aria-label="Eliminar foto ${idx + 1}">✕</button>
      </div>
    </li>
  `
    )
    .join('');

  const contador = document.getElementById('contador_fotos');
  if (contador) {
    contador.textContent = `${estado_publicar.fotos_seleccionadas.length} fotos agregadas. La primera será la imagen principal (portada).`;
  }
}

/* ──────────────────────────────────────────────────────
   7. PRECIO, ÁREA Y DESCRIPCIÓN
   ────────────────────────────────────────────────────── */
function formatear_input_precio() {
  const input = document.getElementById('precio');
  if (!input) return;
  const digitos = input.value.replace(/\D/g, '');
  if (!digitos) {
    input.value = '';
    return;
  }
  const numero = Number.parseInt(digitos, 10);
  if (!Number.isNaN(numero)) {
    input.value = numero.toLocaleString('es-CO');
  }
}

function obtener_precio_numerico() {
  const val = document.getElementById('precio')?.value || '';
  const digitos = val.replace(/\D/g, '');
  if (!digitos) return 0;
  const num = Number.parseInt(digitos, 10);
  return Number.isNaN(num) ? 0 : num;
}

function actualizar_contador_descripcion() {
  const textarea = document.getElementById('descripcion');
  const contador = document.getElementById('contador_descripcion');
  if (textarea && contador) {
    contador.textContent = `${textarea.value.length} / 800 caracteres`;
  }
}

/* ──────────────────────────────────────────────────────
   8. CARGA DE CATÁLOGOS
   ────────────────────────────────────────────────────── */
async function cargar_catalogos() {
  try {
    const [tipos, modos, ciudades, caracteristicas, localidades, tiposDocumento] = await Promise.all([
      fetch(`${API_URL}/TipoInmueble`).then((r) => r.json()),
      fetch(`${API_URL}/ModoTransaccion`).then((r) => r.json()),
      fetch(`${API_URL}/Ciudad`).then((r) => r.json()),
      fetch(`${API_URL}/Caracteristica`).then((r) => r.json()),
      fetch(`${API_URL}/Localidad`).then((r) => r.json()),
      fetch(`${API_URL}/TipoDocumento`).then((r) => (r.ok ? r.json() : [])).catch(() => []),
    ]);

    const select_tipo = document.getElementById('tipo_inmueble');
    if (select_tipo && Array.isArray(tipos)) {
      tipos.forEach((t) =>
        select_tipo.add(new Option(t.nombre, obtener_id(t, ['idTipo', 'idTipoInmueble'])))
      );
    }

    const select_modo = document.getElementById('tipo_operacion');
    if (select_modo && Array.isArray(modos)) {
      modos.forEach((m) =>
        select_modo.add(new Option(m.nombre, obtener_id(m, ['idModo', 'idModoTransaccion'])))
      );
    }

    const select_ciudad = document.getElementById('ciudad');
    if (select_ciudad && Array.isArray(ciudades)) {
      ciudades.forEach((c) => select_ciudad.add(new Option(c.nombre, c.idCiudad)));
    }

    estado_publicar.caracteristicas_disponibles = Array.isArray(caracteristicas) ? caracteristicas : [];
    estado_publicar.catalogo_localidades = Array.isArray(localidades) ? localidades : [];
    estado_publicar.tipos_documento = Array.isArray(tiposDocumento) ? tiposDocumento : [];
    renderizar_amenidades();
    renderizar_documentos_legales();
  } catch (error) {
    console.error(error);
    mostrar_notificacion('No se pudieron cargar las opciones del formulario.', 'error');
  }
}

function renderizar_documentos_legales() {
  const contenedor = document.getElementById('lista_documentos_publicar');
  if (!contenedor) return;

  if (!estado_publicar.tipos_documento.length) {
    contenedor.innerHTML = '<p style="font-size:0.85rem;color:#6B7280;">No hay requisitos documentales activos configurados.</p>';
    return;
  }

  contenedor.innerHTML = estado_publicar.tipos_documento.map((tipo) => {
    const idTipo = tipo.idTipoDocumento;
    const archivo = estado_publicar.documentos_seleccionados.get(idTipo);
    const badge = tipo.esObligatorio
      ? '<span style="background:#FEE2E2;color:#991B1B;font-size:0.72rem;font-weight:700;padding:0.15rem 0.5rem;border-radius:999px;">Obligatorio</span>'
      : '<span style="background:#F3F4F6;color:#4B5563;font-size:0.72rem;font-weight:600;padding:0.15rem 0.5rem;border-radius:999px;">Opcional</span>';

    return `
      <div style="border:1px solid #E5E7EB;border-radius:0.75rem;padding:1rem;background:#FAFAFA;display:flex;flex-direction:column;gap:0.65rem;">
        <div style="display:flex;justify-content:space-between;align-items:flex-start;gap:0.75rem;flex-wrap:wrap;">
          <div>
            <div style="display:flex;align-items:center;gap:0.5rem;flex-wrap:wrap;">
              <strong style="font-size:0.92rem;color:#111827;">${escapar_html(tipo.nombre)}</strong>
              ${badge}
            </div>
            ${tipo.descripcion ? `<p style="font-size:0.78rem;color:#6B7280;margin-top:0.2rem;">${escapar_html(tipo.descripcion)}</p>` : ''}
          </div>
          <div>
            <input type="file" id="input_doc_${idTipo}" accept=".pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png" hidden />
            <button type="button" onclick="document.getElementById('input_doc_${idTipo}').click()" style="background:#1F2937;color:#fff;border:none;padding:0.45rem 0.9rem;border-radius:0.5rem;font-size:0.82rem;font-weight:600;cursor:pointer;">
              ${archivo ? 'Cambiar archivo' : 'Adjuntar archivo'}
            </button>
          </div>
        </div>
        ${
          archivo
            ? `<div style="display:flex;align-items:center;justify-content:space-between;padding:0.55rem 0.75rem;background:#fff;border:1px solid #D1FAE5;border-radius:0.5rem;">
                <span style="font-size:0.82rem;color:#065F46;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">
                  ✓ ${escapar_html(archivo.name)} (${(archivo.size / 1024 / 1024).toFixed(2)} MB)
                </span>
                <button type="button" onclick="quitar_documento_legal(${idTipo})" style="background:none;border:none;color:#DC2626;font-size:0.8rem;font-weight:600;cursor:pointer;">Quitar</button>
              </div>`
            : ''
        }
      </div>
    `;
  }).join('');

  estado_publicar.tipos_documento.forEach((tipo) => {
    const input = document.getElementById(`input_doc_${tipo.idTipoDocumento}`);
    if (!input) return;
    input.addEventListener('change', (e) => {
      const archivo = e.target.files?.[0];
      if (!archivo) return;
      seleccionar_documento_legal(tipo.idTipoDocumento, archivo, e.target);
    });
  });
}

function seleccionar_documento_legal(idTipoDocumento, archivo, inputEl) {
  const ext = archivo.name.includes('.') ? (archivo.name.split('.').pop() || '').toLowerCase() : '';
  const mime = (archivo.type || '').toLowerCase();
  if (!EXTENSIONES_DOCUMENTO_PERMITIDAS.includes(ext) || (mime && !MIMES_DOCUMENTO_PERMITIDOS.includes(mime))) {
    mostrar_notificacion('Formato no permitido. Usa archivos PDF, JPG, JPEG o PNG.', 'error');
    if (inputEl) inputEl.value = '';
    return;
  }

  if (archivo.size > 15 * 1024 * 1024) {
    mostrar_notificacion('El documento supera el tamaño máximo de 15 MB.', 'error');
    if (inputEl) inputEl.value = '';
    return;
  }

  estado_publicar.documentos_seleccionados.set(idTipoDocumento, archivo);
  const elErr = document.getElementById('error_documentos_legales');
  if (elErr) {
    elErr.textContent = '';
    elErr.classList.add('oculto');
  }
  renderizar_documentos_legales();
}

function quitar_documento_legal(idTipoDocumento) {
  estado_publicar.documentos_seleccionados.delete(idTipoDocumento);
  renderizar_documentos_legales();
}

async function recargar_caracteristicas_catalogo() {
  try {
    const resp = await fetch(`${API_URL}/Caracteristica`);
    if (!resp.ok) return;
    const lista = await resp.json();
    if (Array.isArray(lista)) {
      estado_publicar.caracteristicas_disponibles = lista;
    }
  } catch {
    // Silencioso si falla tras publicar
  }
}

/* ──────────────────────────────────────────────────────
   9. VALIDACIÓN Y ENVÍO DEL FORMULARIO
   ────────────────────────────────────────────────────── */
function validar_formulario_publicar() {
  limpiar_errores_formulario();

  const errores = [];
  let primerInvalido = null;

  const registrarError = (idCampo, idError, mensaje) => {
    mostrar_error_campo(idCampo, idError, mensaje);
    errores.push(mensaje);
    if (!primerInvalido) primerInvalido = document.getElementById(idCampo);
  };

  const titulo = document.getElementById('nombre_inmueble')?.value.trim() || '';
  if (!titulo) {
    registrarError('nombre_inmueble', 'error_nombre_inmueble', 'El nombre del inmueble es obligatorio.');
  } else if (titulo.length > 150) {
    registrarError('nombre_inmueble', 'error_nombre_inmueble', 'El nombre no puede superar los 150 caracteres.');
  }

  const idTipo = Number.parseInt(document.getElementById('tipo_inmueble')?.value || '0', 10);
  if (!idTipo || idTipo <= 0) {
    registrarError('tipo_inmueble', 'error_tipo_inmueble', 'Selecciona un tipo de inmueble.');
  }

  const idModo = Number.parseInt(document.getElementById('tipo_operacion')?.value || '0', 10);
  if (!idModo || idModo <= 0) {
    registrarError('tipo_operacion', 'error_tipo_operacion', 'Selecciona el tipo de operación.');
  }

  const precio = obtener_precio_numerico();
  if (precio <= 0) {
    registrarError('precio', 'error_precio', 'Ingresa un precio mayor a $0.');
  } else if (precio > 9999999999) {
    registrarError('precio', 'error_precio', 'El precio no puede superar $9.999.999.999.');
  }

  const estrato = Number.parseInt(document.getElementById('estrato')?.value || '0', 10);
  if (estrato < 1 || estrato > 6) {
    registrarError('estrato', 'error_estrato', 'Selecciona un estrato entre 1 y 6.');
  }

  const idCiudad = Number.parseInt(document.getElementById('ciudad')?.value || '0', 10);
  if (!idCiudad || idCiudad <= 0) {
    registrarError('ciudad', 'error_ciudad', 'Selecciona una ciudad.');
  }

  const idLocalidad = Number.parseInt(document.getElementById('localidad')?.value || '0', 10);
  if (idCiudad > 0 && (!idLocalidad || idLocalidad <= 0)) {
    registrarError('localidad', 'error_localidad', 'Selecciona una localidad o sector.');
  }

  const direccion = document.getElementById('direccion')?.value.trim() || '';
  if (!direccion) {
    registrarError('direccion', 'error_direccion', 'Completa la dirección del inmueble.');
  } else if (direccion.length > 200) {
    registrarError('direccion', 'error_direccion', 'La dirección no puede superar los 200 caracteres.');
  }

  const area = Number.parseInt(document.getElementById('area')?.value || '0', 10);
  if (Number.isNaN(area) || area < 1) {
    registrarError('area', 'error_area', 'El área debe ser mayor a 0 m².');
  }

  const coordsValidacion = leer_y_validar_inputs_coordenadas();
  if (!coordsValidacion.valido) {
    registrarError(
      'input_latitud_mapa',
      'error_coordenadas_mapa',
      'Ingresa latitud y longitud válidas o déjalos vacíos para calcular la ubicación automáticamente.'
    );
    document.getElementById('input_longitud_mapa')?.classList.add('campo_invalido');
  }

  const descripcion = document.getElementById('descripcion')?.value.trim() || '';
  if (!descripcion) {
    registrarError('descripcion', 'error_descripcion', 'La descripción del inmueble es obligatoria.');
  }

  const faltantesObligatorios = estado_publicar.tipos_documento.filter(
    (t) => t.esObligatorio && !estado_publicar.documentos_seleccionados.has(t.idTipoDocumento)
  );
  if (faltantesObligatorios.length > 0) {
    const nombres = faltantesObligatorios.map((t) => t.nombre).join(', ');
    registrarError('lista_documentos_publicar', 'error_documentos_legales', `Adjunta los documentos obligatorios: ${nombres}.`);
  }

  if (errores.length > 0) {
    mostrar_errores_formulario(errores);
    mostrar_notificacion('Completa los campos obligatorios marcados antes de publicar.', 'error');
    primerInvalido?.focus();
    return null;
  }

  const latitudFinal = coordsValidacion.vacio
    ? estado_publicar.ubicacion_mapa.latitud
    : coordsValidacion.latitud;
  const longitudFinal = coordsValidacion.vacio
    ? estado_publicar.ubicacion_mapa.longitud
    : coordsValidacion.longitud;

  return {
    titulo,
    descripcion,
    precio,
    idTipo,
    idModo,
    direccion,
    idLocalidad,
    habitaciones: estado_publicar.contadores.habitaciones,
    banos: estado_publicar.contadores.banios,
    piso: estado_publicar.contadores.piso,
    metrosCuadrados: area,
    estrato,
    latitud: latitudFinal,
    longitud: longitudFinal,
    caracteristicasIds: Array.from(estado_publicar.caracteristicas_seleccionadas),
    nuevasCaracteristicas: [...estado_publicar.nuevas_caracteristicas],
    imagenesUrls: [...estado_publicar.fotos_seleccionadas],
  };
}

async function manejar_envio_formulario(evento) {
  evento.preventDefault();

  if (estado_publicar.subiendo_fotos > 0) {
    mostrar_notificacion('Espera un momento a que terminen de subirse las fotografías.', 'info');
    return;
  }

  const usuario = obtener_usuario_desde_token();
  const token = localStorage.getItem('token');
  if (!usuario || !token) {
    mostrar_errores_formulario(['Tu sesión ha expirado. Inicia sesión nuevamente.']);
    return;
  }

  const payload = validar_formulario_publicar();
  if (!payload) return;

  const botonSubmit = document.getElementById('boton_submit_publicar');
  if (botonSubmit) {
    botonSubmit.disabled = true;
    botonSubmit.textContent =
      payload.latitud === 0 && payload.longitud === 0 ? 'Ubicando en el mapa...' : 'Publicando...';
  }

  try {
    if (payload.latitud === 0 && payload.longitud === 0) {
      await asegurar_coordenadas_antes_de_publicar(payload);
      if (botonSubmit) botonSubmit.textContent = 'Publicando...';
    }

    const respuesta = await fetch(`${API_URL}/Inmueble/completo`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });

    if (respuesta.status === 401) {
      cerrar_sesion_publicar();
      return;
    }

    if (!respuesta.ok) {
      const texto = await respuesta.text();
      let mensajes = [];
      try {
        const json = JSON.parse(texto);
        mensajes = json.errors
          ? Object.values(json.errors).flat()
          : [json.message || json.title || texto];
      } catch {
        mensajes = [texto || 'No se pudo publicar el inmueble.'];
      }
      mostrar_errores_formulario(mensajes);
      mostrar_notificacion(mensajes[0] || 'Error al publicar inmueble.', 'error');
      return;
    }

    const resultadoCrear = await respuesta.json().catch(() => null);
    const idInmuebleCreado = resultadoCrear?.idInmueble;

    let fallosDocumentos = 0;
    if (idInmuebleCreado && estado_publicar.documentos_seleccionados.size > 0) {
      if (botonSubmit) botonSubmit.textContent = 'Subiendo documentos...';
      for (const [idTipoDocumento, archivo] of estado_publicar.documentos_seleccionados.entries()) {
        const formDoc = new FormData();
        formDoc.append('idInmueble', String(idInmuebleCreado));
        formDoc.append('idTipoDocumento', String(idTipoDocumento));
        formDoc.append('archivo', archivo);

        const respDoc = await fetch(`${API_URL}/DocumentoInmueble/subir`, {
          method: 'POST',
          headers: { Authorization: `Bearer ${token}` },
          body: formDoc,
        });

        if (!respDoc.ok) {
          fallosDocumentos += 1;
        }
      }
    }

    await recargar_caracteristicas_catalogo();
    if (fallosDocumentos > 0) {
      mostrar_notificacion('Inmueble creado, pero algunos documentos no se pudieron subir. Puedes completarlos desde Mis Inmuebles.', 'info');
    } else {
      mostrar_notificacion('¡Inmueble y documentos enviados a revisión con éxito!', 'exito');
    }

    const modal = document.getElementById('modal_confirmacion');
    if (modal) modal.classList.remove('modal_confirmacion--oculto');
  } catch (error) {
    console.error('Error al publicar:', error);
    mostrar_errores_formulario(['No se pudo conectar con el servidor. Revisa que la API esté corriendo.']);
    mostrar_notificacion('Error de conexión con el servidor.', 'error');
  } finally {
    if (botonSubmit) {
      botonSubmit.disabled = false;
      botonSubmit.textContent = 'Publicar inmueble';
    }
  }
}

function cerrar_confirmacion() {
  const modal = document.getElementById('modal_confirmacion');
  if (modal) modal.classList.add('modal_confirmacion--oculto');

  document.getElementById('formulario_publicacion')?.reset();
  limpiar_errores_formulario();

  estado_publicar.fotos_seleccionadas = [];
  estado_publicar.documentos_seleccionados.clear();
  renderizar_documentos_legales();
  estado_publicar.caracteristicas_seleccionadas.clear();
  estado_publicar.nuevas_caracteristicas = [];
  estado_publicar.busqueda_amenidades = '';
  estado_publicar.origen_direccion = 'vacia';
  estado_publicar.origen_pin = 'ninguno';
  estado_publicar.ultima_consulta_geocodificada = '';
  estado_publicar.sugerencia_direccion_pendiente = null;
  estado_publicar.contadores = {
    piso: LIMITES_CONTADORES.piso.inicial,
    habitaciones: LIMITES_CONTADORES.habitaciones.inicial,
    banios: LIMITES_CONTADORES.banios.inicial,
  };

  const contenedorLocalidad = document.getElementById('contenedor_localidad');
  const selectLocalidad = document.getElementById('localidad');
  if (contenedorLocalidad) contenedorLocalidad.classList.add('oculto');
  if (selectLocalidad) selectLocalidad.innerHTML = '<option value="" disabled selected>Selecciona localidad</option>';

  const buscadorAmen = document.getElementById('buscador_amenidades');
  if (buscadorAmen) buscadorAmen.value = '';

  const inputArchivoFoto = document.getElementById('input_archivo_foto');
  if (inputArchivoFoto) inputArchivoFoto.value = '';
  ocultar_exito_subida_fotos();

  cambiar_modo_direccion('asistente');
  actualizar_visibilidad_campos_via();
  actualizar_contador_direccion();
  actualizar_contador_descripcion();
  limpiar_pin_mapa();
  renderizar_galeria_fotos();
  renderizar_amenidades();
  Object.keys(LIMITES_CONTADORES).forEach(actualizar_visualizacion_contador);
  globalThis.scrollTo({ top: 0, behavior: 'smooth' });
}

/* ──────────────────────────────────────────────────────
   10. EVENTOS E INICIALIZACIÓN
   ────────────────────────────────────────────────────── */
function registrar_eventos() {
  document.getElementById('formulario_publicacion')?.addEventListener('submit', (e) => {
    void manejar_envio_formulario(e);
  });

  document.getElementById('boton_cerrar_sesion_publicar')?.addEventListener('click', cerrar_sesion_publicar);
  document.getElementById('boton_publicar_otro')?.addEventListener('click', cerrar_confirmacion);

  document.getElementById('ciudad')?.addEventListener('change', () => manejar_cambio_ciudad({ recentrarMapa: true }));
  document.getElementById('localidad')?.addEventListener('change', manejar_cambio_localidad);
  document.getElementById('tipo_inmueble')?.addEventListener('change', () => limpiar_error_campo('tipo_inmueble', 'error_tipo_inmueble'));
  document.getElementById('tipo_operacion')?.addEventListener('change', () => limpiar_error_campo('tipo_operacion', 'error_tipo_operacion'));
  document.getElementById('estrato')?.addEventListener('change', () => limpiar_error_campo('estrato', 'error_estrato'));
  document.getElementById('nombre_inmueble')?.addEventListener('input', () => limpiar_error_campo('nombre_inmueble', 'error_nombre_inmueble'));
  document.getElementById('area')?.addEventListener('input', () => limpiar_error_campo('area', 'error_area'));

  document.getElementById('precio')?.addEventListener('input', () => {
    formatear_input_precio();
    limpiar_error_campo('precio', 'error_precio');
  });

  document.getElementById('descripcion')?.addEventListener('input', () => {
    actualizar_contador_descripcion();
    limpiar_error_campo('descripcion', 'error_descripcion');
  });

  // Contadores numéricos
  document.querySelectorAll('[data-contador]').forEach((btn) => {
    btn.addEventListener('click', () => {
      const campo = btn.dataset.contador;
      const delta = btn.dataset.accion === 'sumar' ? 1 : -1;
      cambiar_contador(campo, delta);
    });
  });

  // Asistente de dirección
  document.getElementById('btn_modo_asistente')?.addEventListener('click', () => cambiar_modo_direccion('asistente'));
  document.getElementById('btn_modo_manual')?.addEventListener('click', () => cambiar_modo_direccion('manual'));

  document.getElementById('dir_tipo_via')?.addEventListener('change', () => {
    actualizar_visibilidad_campos_via();
    sincronizar_direccion_asistente();
  });

  ['dir_via_principal', 'dir_numero_cruce', 'dir_placa', 'dir_referencia_especial', 'dir_complemento'].forEach((id) => {
    document.getElementById(id)?.addEventListener('input', sincronizar_direccion_asistente);
  });

  document.querySelectorAll('[data-prefijo]').forEach((chip) => {
    chip.addEventListener('click', () => agregar_prefijo_complemento(chip.dataset.prefijo));
  });

  document.getElementById('direccion')?.addEventListener('input', (e) => {
    actualizar_contador_direccion();
    limpiar_error_campo('direccion', 'error_direccion');
    if (!_sincronizando_internamente) {
      estado_publicar.origen_direccion = e.target.value.trim() ? 'usuario' : 'vacia';
      ocultar_sugerencia_direccion_mapa();
      programar_geocodificacion_automatica();
    }
  });

  // Mapa y coordenadas opcionales
  document.getElementById('boton_geocodificar_direccion')?.addEventListener('click', () => {
    void geocodificar_direccion_actual({ silencioso: false });
  });
  document.getElementById('boton_limpiar_pin')?.addEventListener('click', restablecer_ubicacion_mapa);
  document.getElementById('boton_aplicar_coordenadas')?.addEventListener('click', () => {
    void aplicar_coordenadas_manuales(true);
  });
  document.getElementById('boton_usar_direccion_mapa')?.addEventListener('click', aplicar_sugerencia_direccion_pendiente);

  ['input_latitud_mapa', 'input_longitud_mapa'].forEach((id) => {
    const inputCoord = document.getElementById(id);
    if (!inputCoord) return;
    inputCoord.addEventListener('input', manejar_input_coordenadas);
    inputCoord.addEventListener('keydown', (e) => {
      if (e.key === 'Enter') {
        e.preventDefault();
        void aplicar_coordenadas_manuales(true);
      }
    });
  });

  // Amenidades y características
  document.getElementById('buscador_amenidades')?.addEventListener('input', (e) => {
    estado_publicar.busqueda_amenidades = e.target.value;
    renderizar_amenidades();
  });

  document.getElementById('boton_agregar_amenidad_nueva')?.addEventListener('click', agregar_amenidad_personalizada);
  document.getElementById('input_nueva_amenidad')?.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') {
      e.preventDefault();
      agregar_amenidad_personalizada();
    }
  });
  document.getElementById('boton_limpiar_amenidades')?.addEventListener('click', limpiar_todas_amenidades);

  document.getElementById('grupo_amenidades')?.addEventListener('click', (e) => {
    const btn = e.target.closest('[data-toggle-carac]');
    if (btn) alternar_amenidad(btn.dataset.toggleCarac);
  });

  document.getElementById('lista_chips_seleccionados')?.addEventListener('click', (e) => {
    const btnId = e.target.closest('[data-quitar-carac-id]');
    if (btnId) {
      alternar_amenidad(btnId.dataset.quitarCaracId);
      return;
    }
    const btnNueva = e.target.closest('[data-quitar-carac-nueva]');
    if (btnNueva) {
      quitar_nueva_caracteristica(Number.parseInt(btnNueva.dataset.quitarCaracNueva, 10));
    }
  });

  // Fotos: arrastrar, seleccionar archivo, portapapeles y URL
  const inputArchivoFoto = document.getElementById('input_archivo_foto');
  const zonaCargaFotos = document.getElementById('zona_carga_fotos');

  document.getElementById('boton_seleccionar_archivos')?.addEventListener('click', (e) => {
    e.stopPropagation();
    inputArchivoFoto?.click();
  });

  document.getElementById('boton_pegar_portapapeles')?.addEventListener('click', (e) => {
    e.stopPropagation();
    void pegar_desde_boton_portapapeles();
  });

  zonaCargaFotos?.addEventListener('click', (e) => {
    if (e.target.closest('button') || e.target === inputArchivoFoto) return;
    inputArchivoFoto?.click();
  });

  zonaCargaFotos?.addEventListener('keydown', (e) => {
    if ((e.key === 'Enter' || e.key === ' ') && !e.target.closest('button')) {
      e.preventDefault();
      inputArchivoFoto?.click();
    }
  });

  inputArchivoFoto?.addEventListener('change', (e) => {
    if (e.target.files?.length) {
      void procesar_archivos_imagen(e.target.files);
      e.target.value = '';
    }
  });

  ['dragenter', 'dragover'].forEach((eventoNombre) => {
    zonaCargaFotos?.addEventListener(eventoNombre, (e) => {
      e.preventDefault();
      e.stopPropagation();
      zonaCargaFotos.classList.add('zona_carga--arrastrando');
    });
  });

  zonaCargaFotos?.addEventListener('dragleave', (e) => {
    e.preventDefault();
    e.stopPropagation();
    if (!zonaCargaFotos.contains(e.relatedTarget)) {
      zonaCargaFotos.classList.remove('zona_carga--arrastrando');
    }
  });

  zonaCargaFotos?.addEventListener('drop', manejar_drop_fotos);

  document.addEventListener('paste', manejar_pegado_portapapeles_evento);

  document.getElementById('boton_agregar_foto_url')?.addEventListener('click', agregar_foto_por_url);
  document.getElementById('input_url_foto')?.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') {
      e.preventDefault();
      agregar_foto_por_url();
    }
  });
  document.getElementById('input_url_foto')?.addEventListener('input', () => limpiar_error_campo('input_url_foto', 'error_url_foto'));

  document.getElementById('galeria_fotos')?.addEventListener('click', (e) => {
    const btnEliminar = e.target.closest('[data-eliminar-foto]');
    if (btnEliminar) {
      eliminar_foto(Number.parseInt(btnEliminar.dataset.eliminarFoto, 10));
      return;
    }
    const btnPortada = e.target.closest('[data-portada-foto]');
    if (btnPortada) {
      establecer_portada_foto(Number.parseInt(btnPortada.dataset.portadaFoto, 10));
      return;
    }
    const btnCopiar = e.target.closest('[data-copiar-link-foto]');
    if (btnCopiar) {
      const idx = Number.parseInt(btnCopiar.dataset.copiarLinkFoto, 10);
      const url = estado_publicar.fotos_seleccionadas[idx];
      if (url) void copiar_link_portapapeles(url);
    }
  });
}

function inicializar() {
  const usuario = verificar_acceso_publicar();
  if (!usuario) return;

  registrar_eventos();
  actualizar_visibilidad_campos_via();
  actualizar_contador_direccion();
  actualizar_contador_descripcion();
  actualizar_texto_coordenadas();
  renderizar_galeria_fotos();
  Object.keys(LIMITES_CONTADORES).forEach(actualizar_visualizacion_contador);
  inicializar_mapa_publicacion();

  void cargar_perfil_propietario();
  void cargar_catalogos();
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', inicializar);
} else {
  inicializar();
}
