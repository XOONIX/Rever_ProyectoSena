'use strict';

const API_BASE = globalThis.API_BASE || (globalThis.location.port === '5500' ? 'https://localhost:7015/api' : '/api');

const estadoMisInmuebles = {
  inmuebles: [],
  contactos: [],
  filtroActual: 'todos',
};

function obtenerUsuarioToken() {
  const token = localStorage.getItem('token');
  if (!token) return null;
  try {
    const base64Url = token.split('.')[1];
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    const p = JSON.parse(jsonPayload);
    return {
      idUsuario: Number(p['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] || p.idUsuario || p.sub),
      idRol: Number(p['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || p.role),
      nombre: p.nombre || 'Vendedor',
    };
  } catch {
    return null;
  }
}

function escaparHtml(valor) {
  return String(valor ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function mostrarNotificacionLocal(mensaje, tipo = 'info') {
  const contenedor = document.getElementById('contenedor_notificaciones');
  if (!contenedor) return;

  const colores = {
    exito: '#10B981',
    error: '#EF4444',
    info: '#3B82F6',
  };

  const notif = document.createElement('div');
  notif.setAttribute('role', 'alert');
  notif.style.cssText =
    `padding:0.75rem 1.25rem;border-radius:0.5rem;font-size:0.875rem;font-weight:600;color:#fff;background:${colores[tipo] || colores.info};box-shadow:0 4px 12px rgba(0,0,0,0.15);`;
  notif.textContent = mensaje;
  contenedor.appendChild(notif);
  setTimeout(() => notif.remove(), 3500);
}

function normalizarCategoriaEstado(nombreEstado) {
  const norm = String(nombreEstado || '').toLowerCase();
  if (norm.includes('aprob') || norm.includes('public')) return 'activo';
  if (norm.includes('rechaz')) return 'inactivo';
  return 'pendiente';
}

function actualizarContadores() {
  const total = estadoMisInmuebles.inmuebles.length;
  const activos = estadoMisInmuebles.inmuebles.filter((i) => normalizarCategoriaEstado(i.estado) === 'activo').length;
  const pendientes = estadoMisInmuebles.inmuebles.filter((i) => normalizarCategoriaEstado(i.estado) === 'pendiente').length;
  const inactivos = estadoMisInmuebles.inmuebles.filter((i) => normalizarCategoriaEstado(i.estado) === 'inactivo').length;

  const setTxt = (id, val) => {
    const el = document.getElementById(id);
    if (el) el.textContent = String(val);
  };
  setTxt('total_inmuebles', total);
  setTxt('inmuebles_activos', activos);
  setTxt('inmuebles_pendientes', pendientes);
  setTxt('inmuebles_inactivos', inactivos);
}

function renderizarInmuebles() {
  const grid = document.getElementById('grid_inmuebles');
  const estadoVacio = document.getElementById('estado_vacio');
  if (!grid || !estadoVacio) return;

  const filtrados = estadoMisInmuebles.inmuebles.filter((item) => {
    if (estadoMisInmuebles.filtroActual === 'todos') return true;
    return normalizarCategoriaEstado(item.estado) === estadoMisInmuebles.filtroActual;
  });

  if (filtrados.length === 0) {
    grid.innerHTML = '';
    estadoVacio.classList.remove('oculto');
    return;
  }

  estadoVacio.classList.add('oculto');

  grid.innerHTML = filtrados.map((item) => {
    const cat = normalizarCategoriaEstado(item.estado);
    const etiquetas = {
      activo: { texto: 'Aprobado', bg: '#DCFCE7', color: '#166534' },
      pendiente: { texto: 'Pendiente', bg: '#FEF3C7', color: '#92400E' },
      inactivo: { texto: 'Rechazado', bg: '#FEE2E2', color: '#991B1B' },
    };
    const est = etiquetas[cat] || etiquetas.pendiente;
    const precio = Number(item.precio || 0).toLocaleString('es-CO');
    const img = item.imagenUrl || '../assets/logo.png';

    return `
      <article style="background:#fff;border:1px solid #E5E7EB;border-radius:0.85rem;overflow:hidden;display:flex;flex-direction:column;box-shadow:0 2px 8px rgba(0,0,0,0.04);">
        <div style="position:relative;height:180px;background:#111827;">
          <img src="${escaparHtml(img)}" alt="${escaparHtml(item.titulo)}" style="width:100%;height:100%;object-fit:cover;" onerror="this.src='../assets/logo.png'" />
          <span style="position:absolute;top:0.75rem;right:0.75rem;background:${est.bg};color:${est.color};font-size:0.75rem;font-weight:700;padding:0.25rem 0.65rem;border-radius:999px;">
            ${est.texto}
          </span>
        </div>
        <div style="padding:1rem;display:flex;flex-direction:column;gap:0.5rem;flex:1;">
          <h3 style="margin:0;font-size:1.05rem;font-weight:700;color:#111827;">${escaparHtml(item.titulo)}</h3>
          <p style="margin:0;font-size:0.95rem;font-weight:700;color:#B48E48;">$${precio}</p>
          <p style="margin:0;font-size:0.82rem;color:#6B7280;">${escaparHtml(item.localidad || '')}${item.ciudad ? `, ${escaparHtml(item.ciudad)}` : ''}</p>
          <p style="margin:0;font-size:0.8rem;color:#4B5563;">
            Documentos: <strong>${item.documentosAprobados ?? 0}</strong> aprobados · <strong>${item.documentosPendientes ?? 0}</strong> pendientes (${item.documentosSubidos ?? 0} subidos)
          </p>
          ${
            item.observacionRechazo
              ? `<p style="margin:0;padding:0.5rem;border-radius:0.4rem;background:#FEF2F2;color:#991B1B;font-size:0.78rem;"><strong>Observación:</strong> ${escaparHtml(item.observacionRechazo)}</p>`
              : ''
          }
          <div style="display:flex;gap:0.5rem;margin-top:auto;padding-top:0.75rem;flex-wrap:wrap;">
            <a href="vendedor_detalle_inmueble.html?id=${item.idInmueble}" style="flex:1;text-align:center;background:#1F2937;color:#fff;text-decoration:none;padding:0.5rem 0.75rem;border-radius:0.5rem;font-size:0.82rem;font-weight:600;">
              Editar / Documentos
            </a>
            <a href="pantalla_detalle.html?id=${item.idInmueble}" style="text-align:center;background:#F3F4F6;color:#111827;text-decoration:none;padding:0.5rem 0.75rem;border-radius:0.5rem;font-size:0.82rem;font-weight:600;">
              Ver
            </a>
            <button type="button" onclick="eliminar_mi_inmueble(${item.idInmueble})" style="background:#FEE2E2;color:#991B1B;border:none;padding:0.5rem 0.75rem;border-radius:0.5rem;font-size:0.82rem;font-weight:600;cursor:pointer;">
              Eliminar
            </button>
          </div>
        </div>
      </article>
    `;
  }).join('');
}

function renderizarInteresados() {
  const contenedor = document.getElementById('lista_interesados');
  if (!contenedor) return;

  if (!estadoMisInmuebles.contactos.length) {
    contenedor.innerHTML = '<p style="font-size:0.9rem;color:#6B7280;">Aún no has recibido mensajes de compradores interesados.</p>';
    return;
  }

  contenedor.innerHTML = estadoMisInmuebles.contactos.map((c) => {
    const fecha = c.fecha ? new Date(c.fecha).toLocaleString('es-CO') : '';
    return `
      <div style="background:#fff;border:1px solid #E5E7EB;border-radius:0.75rem;padding:1rem;display:flex;flex-direction:column;gap:0.4rem;">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:0.5rem;flex-wrap:wrap;">
          <strong style="color:#111827;">${escaparHtml(c.nombreComprador || 'Comprador interesado')}</strong>
          <span style="font-size:0.78rem;color:#6B7280;">${escaparHtml(fecha)}</span>
        </div>
        <p style="margin:0;font-size:0.82rem;color:#4B5563;">
          Propiedad: <strong>${escaparHtml(c.tituloInmueble || `Inmueble #${c.idInmueble}`)}</strong>
        </p>
        <p style="margin:0.25rem 0;font-size:0.9rem;color:#1F2937;background:#F9FAFB;padding:0.65rem;border-radius:0.5rem;">
          ${escaparHtml(c.mensaje)}
        </p>
        <p style="margin:0;font-size:0.82rem;color:#4B5563;">
          Correo: <a href="mailto:${escaparHtml(c.correoComprador || '')}">${escaparHtml(c.correoComprador || 'No disponible')}</a>
          · Teléfono: <a href="tel:${escaparHtml(c.telefonoComprador || '')}">${escaparHtml(c.telefonoComprador || 'No disponible')}</a>
        </p>
      </div>
    `;
  }).join('');
}

function aplicar_filtro(filtro, boton) {
  estadoMisInmuebles.filtroActual = filtro;
  document.querySelectorAll('.barra_filtros button').forEach((btn) => {
    btn.className = btn === boton ? 'filtro_activo' : 'filtro';
  });
  renderizarInmuebles();
}

async function eliminar_mi_inmueble(idInmueble) {
  if (!window.confirm('¿Seguro que deseas eliminar este inmueble? Esta acción no se puede deshacer.')) {
    return;
  }

  const token = localStorage.getItem('token');
  try {
    const resp = await fetch(`${API_BASE}/Inmueble/${idInmueble}`, {
      method: 'DELETE',
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!resp.ok) {
      throw new Error((await resp.text()) || 'No se pudo eliminar el inmueble.');
    }

    estadoMisInmuebles.inmuebles = estadoMisInmuebles.inmuebles.filter((i) => i.idInmueble !== idInmueble);
    actualizarContadores();
    renderizarInmuebles();
    mostrarNotificacionLocal('Inmueble eliminado correctamente.', 'exito');
  } catch (error) {
    mostrarNotificacionLocal(error.message || 'Error al eliminar inmueble.', 'error');
  }
}

function volver_a_inicio() {
  window.location.href = 'index.html';
}

function ir_a_publicar() {
  window.location.href = 'publicar_inmueble.html';
}

document.addEventListener('DOMContentLoaded', async () => {
  const usuario = obtenerUsuarioToken();
  const token = localStorage.getItem('token');

  if (!usuario || !token) {
    window.location.href = 'login.html?volver=mis_inmuebles.html';
    return;
  }

  if (usuario.idRol !== 1 && usuario.idRol !== 2) {
    window.location.href = 'index.html';
    return;
  }

  const estadoCarga = document.getElementById('estado_carga');
  if (estadoCarga) estadoCarga.classList.remove('oculto');

  try {
    const [respInmuebles, respContactos] = await Promise.all([
      fetch(`${API_BASE}/Inmueble/mis-inmuebles`, { headers: { Authorization: `Bearer ${token}` } }),
      fetch(`${API_BASE}/Contacto/recibidos`, { headers: { Authorization: `Bearer ${token}` } }),
    ]);

    if (respInmuebles.status === 401 || respInmuebles.status === 403) {
      window.location.href = 'login.html';
      return;
    }

    estadoMisInmuebles.inmuebles = respInmuebles.ok ? await respInmuebles.json() : [];
    estadoMisInmuebles.contactos = respContactos.ok ? await respContactos.json() : [];

    actualizarContadores();
    renderizarInmuebles();
    renderizarInteresados();
  } catch (error) {
    console.error(error);
    mostrarNotificacionLocal('Error cargando tus inmuebles.', 'error');
  } finally {
    if (estadoCarga) estadoCarga.classList.add('oculto');
  }
});
