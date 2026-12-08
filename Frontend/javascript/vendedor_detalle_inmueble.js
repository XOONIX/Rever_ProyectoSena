'use strict';

const API_BASE = globalThis.API_BASE || (globalThis.location.port === '5500' ? 'https://localhost:7015/api' : '/api');

let inmuebleActual = null;
let idInmuebleUrl = null;

function escaparHtml(valor) {
  return String(valor ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function obtenerIdInmuebleUrl() {
  const params = new URLSearchParams(window.location.search);
  const id = Number.parseInt(params.get('id'), 10);
  return Number.isNaN(id) || id <= 0 ? null : id;
}

async function cargarInmueble() {
  const token = localStorage.getItem('token');
  const resp = await fetch(`${API_BASE}/Inmueble/${idInmuebleUrl}`, {
    headers: { Authorization: `Bearer ${token}` },
  });

  if (!resp.ok) {
    throw new Error('No se pudo cargar la información del inmueble.');
  }

  inmuebleActual = await resp.json();

  document.getElementById('title').value = inmuebleActual.titulo || '';
  document.getElementById('address').value = inmuebleActual.direccion || '';
  document.getElementById('price').value = inmuebleActual.precio || '';
  document.getElementById('area').value = inmuebleActual.metrosCuadrados || '';
  document.getElementById('rooms').value = inmuebleActual.habitaciones ?? 0;
  document.getElementById('bathrooms').value = inmuebleActual.baños ?? inmuebleActual.banos ?? 0;
  document.getElementById('floors').value = inmuebleActual.pisos || 1;
  document.getElementById('estrato').value = inmuebleActual.estrato || 1;
  document.getElementById('description').value = inmuebleActual.descripcion || '';

  const banner = document.getElementById('banner_estado_inmueble');
  if (banner) {
    const nombresEstado = { 1: 'Pendiente de revisión', 2: 'Aprobado y publicado', 3: 'Rechazado' };
    const textoEstado = nombresEstado[inmuebleActual.idEstado] || `Estado #${inmuebleActual.idEstado}`;
    const obs = inmuebleActual.observacionRechazo
      ? ` — <strong>Observación:</strong> ${escaparHtml(inmuebleActual.observacionRechazo)}`
      : '';
    banner.innerHTML = `<strong>Estado actual:</strong> ${textoEstado}${obs}`;
  }
}

async function cargarDocumentosVendedor() {
  const contenedor = document.getElementById('contenedor_documentos_vendedor');
  if (!contenedor) return;

  const token = localStorage.getItem('token');
  const [respResumen, respTipos] = await Promise.all([
    fetch(`${API_BASE}/DocumentoInmueble/inmueble/${idInmuebleUrl}`, {
      headers: { Authorization: `Bearer ${token}` },
    }),
    fetch(`${API_BASE}/TipoDocumento`),
  ]);

  if (!respResumen.ok) {
    contenedor.innerHTML = '<p style="color:#DC2626;font-size:0.85rem;">No se pudieron cargar los documentos del inmueble.</p>';
    return;
  }

  const resumen = await respResumen.json();
  const tipos = respTipos.ok ? await respTipos.json() : [];
  const subidosPorTipo = new Map((resumen.documentosSubidos || []).map((d) => [d.idTipoDocumento, d]));

  if (!tipos.length) {
    contenedor.innerHTML = '<p style="color:#6B7280;font-size:0.85rem;">No hay tipos de documento configurados.</p>';
    return;
  }

  contenedor.innerHTML = tipos.map((tipo) => {
    const doc = subidosPorTipo.get(tipo.idTipoDocumento);
    const colores = {
      aprobado: 'background:#DCFCE7;color:#166534;',
      rechazado: 'background:#FEE2E2;color:#991B1B;',
      pendiente: 'background:#FEF3C7;color:#92400E;',
    };

    const badgeEstado = doc
      ? `<span style="font-size:0.74rem;font-weight:700;padding:0.2rem 0.6rem;border-radius:999px;${colores[doc.estadoValidacion] || colores.pendiente}">${escaparHtml(doc.estadoValidacion)}</span>`
      : '<span style="font-size:0.74rem;font-weight:600;padding:0.2rem 0.6rem;border-radius:999px;background:#F3F4F6;color:#4B5563;">Sin subir</span>';

    return `
      <div style="border:1px solid #E5E7EB;border-radius:0.65rem;padding:0.85rem;background:#FAFAFA;display:flex;flex-direction:column;gap:0.5rem;">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:0.5rem;flex-wrap:wrap;">
          <div>
            <strong style="font-size:0.92rem;color:#111827;">${escaparHtml(tipo.nombre)}</strong>
            ${tipo.esObligatorio ? '<span style="color:#991B1B;font-size:0.74rem;margin-left:0.35rem;">(Obligatorio)</span>' : '<span style="color:#6B7280;font-size:0.74rem;margin-left:0.35rem;">(Opcional)</span>'}
            ${tipo.descripcion ? `<p style="font-size:0.78rem;color:#6B7280;margin:0.15rem 0 0;">${escaparHtml(tipo.descripcion)}</p>` : ''}
          </div>
          ${badgeEstado}
        </div>
        ${doc?.nombreOriginal ? `<p style="font-size:0.8rem;color:#374151;margin:0;">Archivo: <strong>${escaparHtml(doc.nombreOriginal)}</strong></p>` : ''}
        ${doc?.observacion ? `<p style="font-size:0.8rem;color:#991B1B;margin:0;"><strong>Observación del revisor:</strong> ${escaparHtml(doc.observacion)}</p>` : ''}
        <div style="display:flex;gap:0.5rem;flex-wrap:wrap;align-items:center;">
          <input type="file" id="archivo_doc_${tipo.idTipoDocumento}" accept=".pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png" hidden />
          <button type="button" onclick="document.getElementById('archivo_doc_${tipo.idTipoDocumento}').click()" style="background:#1F2937;color:#fff;border:none;padding:0.45rem 0.85rem;border-radius:0.45rem;font-size:0.8rem;font-weight:600;cursor:pointer;">
            ${doc ? 'Reemplazar archivo' : 'Subir archivo'}
          </button>
          ${
            doc
              ? `<button type="button" onclick="verDocumentoVendedor(${doc.idDocumento})" style="background:#E5E7EB;color:#111827;border:none;padding:0.45rem 0.85rem;border-radius:0.45rem;font-size:0.8rem;font-weight:600;cursor:pointer;">Ver documento</button>`
              : ''
          }
        </div>
      </div>
    `;
  }).join('');

  tipos.forEach((tipo) => {
    const input = document.getElementById(`archivo_doc_${tipo.idTipoDocumento}`);
    if (!input) return;
    input.addEventListener('change', async (e) => {
      const archivo = e.target.files?.[0];
      if (!archivo) return;
      await subirDocumentoVendedor(tipo.idTipoDocumento, archivo, e.target);
    });
  });
}

async function subirDocumentoVendedor(idTipoDocumento, archivo, inputEl) {
  const ext = archivo.name.includes('.') ? (archivo.name.split('.').pop() || '').toLowerCase() : '';
  const mime = (archivo.type || '').toLowerCase();
  const extensionesPermitidas = ['pdf', 'jpg', 'jpeg', 'png'];
  const mimesPermitidos = ['application/pdf', 'image/jpeg', 'image/jpg', 'image/png'];
  if (!extensionesPermitidas.includes(ext) || (mime && !mimesPermitidos.includes(mime))) {
    alert('Formato no permitido. Usa archivos PDF, JPG, JPEG o PNG.');
    if (inputEl) inputEl.value = '';
    return;
  }

  if (archivo.size > 15 * 1024 * 1024) {
    alert('El archivo no puede superar los 15 MB.');
    if (inputEl) inputEl.value = '';
    return;
  }

  const token = localStorage.getItem('token');
  const form = new FormData();
  form.append('idInmueble', String(idInmuebleUrl));
  form.append('idTipoDocumento', String(idTipoDocumento));
  form.append('archivo', archivo);

  try {
    const resp = await fetch(`${API_BASE}/DocumentoInmueble/subir`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}` },
      body: form,
    });
    if (!resp.ok) {
      throw new Error((await resp.text()) || 'No se pudo subir el documento.');
    }
    alert('Documento subido correctamente.');
    await cargarDocumentosVendedor();
  } catch (error) {
    alert(error.message || 'Error al subir el documento.');
  } finally {
    if (inputEl) inputEl.value = '';
  }
}

async function verDocumentoVendedor(idDocumento) {
  const token = localStorage.getItem('token');
  try {
    const resp = await fetch(`${API_BASE}/DocumentoInmueble/${idDocumento}/descargar`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!resp.ok) {
      throw new Error((await resp.text()) || 'No se pudo descargar el documento.');
    }
    const blob = await resp.blob();
    const url = URL.createObjectURL(blob);
    window.open(url, '_blank', 'noopener');
    setTimeout(() => URL.revokeObjectURL(url), 60000);
  } catch (error) {
    alert(error.message || 'Error al abrir el documento.');
  }
}

document.getElementById('editPropertyForm')?.addEventListener('submit', async (e) => {
  e.preventDefault();
  if (!inmuebleActual) return;

  const btn = document.getElementById('btnGuardarCambios');
  if (btn) {
    btn.disabled = true;
    btn.textContent = 'Guardando...';
  }

  const token = localStorage.getItem('token');
  const payload = {
    ...inmuebleActual,
    titulo: document.getElementById('title').value.trim(),
    direccion: document.getElementById('address').value.trim(),
    precio: Number.parseFloat(document.getElementById('price').value),
    metrosCuadrados: Number.parseInt(document.getElementById('area').value, 10),
    habitaciones: Number.parseInt(document.getElementById('rooms').value, 10),
    baños: Number.parseInt(document.getElementById('bathrooms').value, 10),
    pisos: Number.parseInt(document.getElementById('floors').value, 10),
    estrato: Number.parseInt(document.getElementById('estrato').value, 10),
    descripcion: document.getElementById('description').value.trim(),
  };

  try {
    const resp = await fetch(`${API_BASE}/Inmueble`, {
      method: 'PUT',
      headers: {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });

    if (!resp.ok) {
      throw new Error((await resp.text()) || 'No se pudieron guardar los cambios.');
    }

    alert('¡Cambios guardados con éxito!');
    await cargarInmueble();
  } catch (error) {
    alert(error.message || 'Error al guardar los cambios.');
  } finally {
    if (btn) {
      btn.disabled = false;
      btn.textContent = 'Guardar Cambios';
    }
  }
});

document.addEventListener('DOMContentLoaded', async () => {
  const token = localStorage.getItem('token');
  idInmuebleUrl = obtenerIdInmuebleUrl();

  if (!token) {
    window.location.href = 'login.html';
    return;
  }

  if (!idInmuebleUrl) {
    alert('No se especificó un inmueble válido.');
    window.location.href = 'mis_inmuebles.html';
    return;
  }

  try {
    await Promise.all([cargarInmueble(), cargarDocumentosVendedor()]);
  } catch (error) {
    alert(error.message || 'Error al cargar el inmueble.');
  }
});
