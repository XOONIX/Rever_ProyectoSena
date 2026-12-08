var API_BASE = globalThis.API_BASE || (globalThis.location.port === '5500' ? 'https://localhost:7015/api' : '/api');

const ICONO_USUARIO_DEFAULT = '../assets/iconos/usuario.svg';
const EXTENSIONES_FOTO_PERMITIDAS = ['jpg', 'jpeg', 'png', 'webp'];
const MIMES_FOTO_PERMITIDOS = ['image/jpeg', 'image/jpg', 'image/png', 'image/webp'];
let archivoFotoPendiente = null;

// ==========================================
// 1. FUNCIONES AUXILIARES DE LA INTERFAZ
// ==========================================

function obtenerIdUsuarioDesdeToken(jwtToken) {
    if (!jwtToken) return null;
    try {
        const base64Url = jwtToken.split('.')[1];
        const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
        const jsonPayload = decodeURIComponent(atob(base64).split('').map(c =>
            '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2)
        ).join(''));

        const payload = JSON.parse(jsonPayload);
        return payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier']
            || payload.idUsuario
            || payload.sub
            || payload.id
            || null;
    } catch {
        return null;
    }
}

function alertarPersonalizado(mensaje) {
    alert(mensaje);
}

function resetBotonSubmit(boton) {
    if (boton) {
        boton.disabled = false;
        boton.textContent = 'Guardar Cambios';
    }
}

function volver_a_inicio() {
    window.location.href = 'index.html';
}

function cancelar() {
    window.location.reload();
}

function alternar_visibilidad_contrasena(idInput, boton) {
    const input = document.getElementById(idInput);
    if (!input) return;

    if (input.type === 'password') {
        input.type = 'text';
        boton.classList.add('visible');
    } else {
        input.type = 'password';
        boton.classList.remove('visible');
    }
}

function abrir_selector_imagen() {
    document.getElementById('input_imagen_perfil')?.click();
}

function manejar_cambio_imagen(event) {
    const archivo = event.target.files?.[0];
    if (!archivo) return;

    const ext = archivo.name.includes('.') ? (archivo.name.split('.').pop() || '').toLowerCase() : '';
    const mime = (archivo.type || '').toLowerCase();
    if ((ext && !EXTENSIONES_FOTO_PERMITIDAS.includes(ext)) || !MIMES_FOTO_PERMITIDOS.includes(mime)) {
        alert('Formato no permitido. Usa imágenes JPG, JPEG, PNG o WEBP.');
        event.target.value = '';
        return;
    }

    if (archivo.size > 10 * 1024 * 1024) {
        alert('La imagen no puede superar los 10 MB.');
        event.target.value = '';
        return;
    }

    archivoFotoPendiente = archivo;

    const lector = new FileReader();
    lector.onload = function (e) {
        const imgPerfil = document.getElementById('imagen_perfil_actual');
        if (imgPerfil) {
            imgPerfil.src = e.target.result;
        }
        document.getElementById('boton_eliminar_foto')?.classList.remove('oculto');
    };
    lector.readAsDataURL(archivo);
}

async function eliminar_foto_perfil() {
    const token = localStorage.getItem('token');
    const idUsuario = document.getElementById('id_usuario')?.value || obtenerIdUsuarioDesdeToken(token);
    const imgPerfil = document.getElementById('imagen_perfil_actual');
    const inputArchivo = document.getElementById('input_imagen_perfil');
    const btnEliminarFoto = document.getElementById('boton_eliminar_foto');

    // Si solo había una vista previa local sin subir
    if (archivoFotoPendiente && !localStorage.getItem('foto_perfil_url')) {
        archivoFotoPendiente = null;
        if (inputArchivo) inputArchivo.value = '';
        if (imgPerfil) imgPerfil.src = ICONO_USUARIO_DEFAULT;
        btnEliminarFoto?.classList.add('oculto');
        return;
    }

    if (!token || !idUsuario) {
        window.location.href = 'login.html';
        return;
    }

    try {
        const response = await fetch(`${API_BASE}/Usuario/${idUsuario}/foto`, {
            method: 'DELETE',
            headers: {
                'Authorization': `Bearer ${token}`
            }
        });

        if (!response.ok) {
            const errorTexto = await response.text();
            throw new Error(errorTexto || 'No se pudo eliminar la foto de perfil.');
        }

        archivoFotoPendiente = null;
        if (inputArchivo) inputArchivo.value = '';
        if (imgPerfil) imgPerfil.src = ICONO_USUARIO_DEFAULT;
        btnEliminarFoto?.classList.add('oculto');
        localStorage.removeItem('foto_perfil_url');
        alert('Foto de perfil eliminada.');
    } catch (error) {
        alert('Error: ' + error.message);
    }
}

// ==========================================
// 2. CARGA INICIAL DE DATOS DEL USUARIO (GET)
// ==========================================

document.addEventListener('DOMContentLoaded', async function () {
    const token = localStorage.getItem('token');

    if (!token) {
        alert('Sesión no válida o expirada. Por favor, inicia sesión de nuevo.');
        window.location.href = 'login.html';
        return;
    }

    const idUsuario = obtenerIdUsuarioDesdeToken(token);

    if (!idUsuario) {
        alert('El token de sesión no es válido. Por favor, inicia sesión nuevamente.');
        window.location.href = 'login.html';
        return;
    }

    try {
        const response = await fetch(`${API_BASE}/Usuario/${idUsuario}`, {
            method: 'GET',
            headers: {
                'Authorization': `Bearer ${token}`,
                'Content-Type': 'application/json'
            }
        });

        if (response.status === 401) {
            localStorage.removeItem('token');
            localStorage.removeItem('sesion_activa');
            window.location.href = 'login.html';
            return;
        }

        if (!response.ok) {
            const errorTexto = await response.text();
            throw new Error(errorTexto || 'No se pudieron cargar los datos del perfil.');
        }

        const usuario = await response.json();

        if (document.getElementById('id_usuario')) document.getElementById('id_usuario').value = usuario.idUsuario || idUsuario;
        if (document.getElementById('nombre_completo')) document.getElementById('nombre_completo').value = usuario.nombre || '';
        if (document.getElementById('correo_electronico')) document.getElementById('correo_electronico').value = usuario.correo || '';
        if (document.getElementById('telefono_contacto')) document.getElementById('telefono_contacto').value = usuario.telefono || '';

        const selectRol = document.getElementById('tipo_usuario');
        if (selectRol && usuario.idRol) {
            if (Number(usuario.idRol) === 1) {
                const opcionAdmin = document.createElement('option');
                opcionAdmin.value = '1';
                opcionAdmin.textContent = 'Administrador';
                selectRol.appendChild(opcionAdmin);
                selectRol.value = '1';
                selectRol.disabled = true;
            } else {
                selectRol.value = String(usuario.idRol);
            }
        }

        const imgPerfil = document.getElementById('imagen_perfil_actual');
        const btnEliminarFoto = document.getElementById('boton_eliminar_foto');
        if (usuario.fotoPerfilUrl) {
            if (imgPerfil) {
                imgPerfil.src = usuario.fotoPerfilUrl;
                imgPerfil.onerror = () => { imgPerfil.src = ICONO_USUARIO_DEFAULT; };
            }
            btnEliminarFoto?.classList.remove('oculto');
            localStorage.setItem('foto_perfil_url', usuario.fotoPerfilUrl);
        } else {
            if (imgPerfil) imgPerfil.src = ICONO_USUARIO_DEFAULT;
            btnEliminarFoto?.classList.add('oculto');
            localStorage.removeItem('foto_perfil_url');
        }
    } catch (error) {
        alert('Error: ' + error.message);
        console.error('Error al obtener datos del usuario:', error);
    }
});

// ==========================================
// 3. ENVÍO DEL FORMULARIO Y ACTUALIZACIÓN (PUT)
// ==========================================

document.getElementById('formulario_perfil')?.addEventListener('submit', async function (e) {
    e.preventDefault();

    const botonSubmit = e.target.querySelector('button[type="submit"]');
    botonSubmit.disabled = true;
    botonSubmit.textContent = 'Guardando...';

    const nombre = document.getElementById('nombre_completo').value.trim();
    const telefono = document.getElementById('telefono_contacto').value.trim();
    const nuevaContrasena = document.getElementById('nueva_contrasena').value;
    const confirmarNuevaContrasena = document.getElementById('confirmar_nueva_contrasena').value;

    if (!nombre) {
        alert('El nombre completo no puede estar vacío.');
        resetBotonSubmit(botonSubmit);
        return;
    }

    if (!telefono || telefono.length < 7) {
        alert('Por favor ingresa un número de teléfono válido.');
        resetBotonSubmit(botonSubmit);
        return;
    }

    if (nuevaContrasena || confirmarNuevaContrasena) {
        if (nuevaContrasena !== confirmarNuevaContrasena) {
            alert('Las nuevas contraseñas no coinciden.');
            resetBotonSubmit(botonSubmit);
            return;
        }

        if (nuevaContrasena.length < 8) {
            alert('La nueva contraseña debe tener al menos 8 caracteres.');
            resetBotonSubmit(botonSubmit);
            return;
        }
    }

    const token = localStorage.getItem('token');
    const idUsuario = document.getElementById('id_usuario')?.value || obtenerIdUsuarioDesdeToken(token);

    if (!token || !idUsuario) {
        alert('Error al identificar al usuario. Inicia sesión nuevamente.');
        resetBotonSubmit(botonSubmit);
        return;
    }

    try {
        let fotoPerfilUrl = undefined;

        // 1. Subir la foto si el usuario seleccionó una nueva imagen
        if (archivoFotoPendiente) {
            const formData = new FormData();
            formData.append('archivo', archivoFotoPendiente);

            const respFoto = await fetch(`${API_BASE}/Usuario/${idUsuario}/foto`, {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${token}`
                },
                body: formData
            });

            if (!respFoto.ok) {
                const errTexto = await respFoto.text();
                throw new Error(errTexto || 'No se pudo subir la foto de perfil.');
            }

            const dataFoto = await respFoto.json();
            fotoPerfilUrl = dataFoto.fotoPerfilUrl;
            archivoFotoPendiente = null;
            if (fotoPerfilUrl) {
                localStorage.setItem('foto_perfil_url', fotoPerfilUrl);
            }
        }

        // 2. Actualizar datos del perfil con el endpoint seguro PUT /api/Usuario/perfil
        const selectRol = document.getElementById('tipo_usuario');
        const idRol = selectRol && !selectRol.disabled
            ? Number.parseInt(selectRol.value, 10)
            : null;

        const datos = {
            idUsuario: Number.parseInt(idUsuario, 10),
            nombre: nombre,
            telefono: telefono,
            idRol: Number.isNaN(idRol) ? null : idRol,
            nuevaContraseña: nuevaContrasena || null,
            fotoPerfilUrl: fotoPerfilUrl ?? null
        };

        // No sobreescribir fotoPerfilUrl si no se subió una nueva
        if (fotoPerfilUrl === undefined) {
            delete datos.fotoPerfilUrl;
        }

        const response = await fetch(`${API_BASE}/Usuario/perfil`, {
            method: 'PUT',
            headers: {
                'Authorization': `Bearer ${token}`,
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(datos)
        });

        if (!response.ok) {
            const errorTexto = await response.text();
            throw new Error(errorTexto || 'Error al actualizar la información.');
        }

        alert('¡Perfil actualizado correctamente!');
        window.location.href = 'index.html';
    } catch (error) {
        alert('Error: ' + error.message);
        console.error('Error durante la actualización:', error);
        resetBotonSubmit(botonSubmit);
    }
});

// ==========================================
// 4. ZONA DE PELIGRO (ELIMINAR CUENTA)
// ==========================================

function eliminar_cuenta() {
    const modal = document.getElementById('modal_confirmacion');
    const inputConfirmacion = document.getElementById('modal_input_confirmacion');
    const btnCancelar = document.getElementById('modal_btn_cancelar');
    const btnConfirmar = document.getElementById('modal_btn_confirmar');

    inputConfirmacion.value = '';
    modal.classList.add('activo');

    btnCancelar.onclick = () => {
        modal.classList.remove('activo');
    };

    btnConfirmar.onclick = async () => {
        if (inputConfirmacion.value.trim() !== 'ELIMINAR') {
            alertarPersonalizado('Debes escribir la palabra ELIMINAR para continuar.');
            return;
        }

        modal.classList.remove('activo');

        const token = localStorage.getItem('token');
        const idUsuario = document.getElementById('id_usuario')?.value || obtenerIdUsuarioDesdeToken(token);

        if (!token || !idUsuario) {
            window.location.href = 'login.html';
            return;
        }

        try {
            const response = await fetch(`${API_BASE}/Usuario/${idUsuario}`, {
                method: 'DELETE',
                headers: {
                    'Authorization': `Bearer ${token}`,
                    'Content-Type': 'application/json'
                }
            });

            if (!response.ok) {
                const errorTexto = await response.text();
                throw new Error(errorTexto || 'No se pudo eliminar la cuenta.');
            }

            localStorage.clear();
            window.location.href = 'login.html';
        } catch (error) {
            console.error('Error al eliminar la cuenta:', error);
            alertarPersonalizado('Error: ' + error.message);
        }
    };
}
