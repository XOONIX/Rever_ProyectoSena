var API_BASE = globalThis.API_BASE || (globalThis.location.port === '5500' ? 'https://localhost:7015/api' : '/api');

function alternar_visibilidad_contrasena(id_campo, boton) {
    var campo = document.getElementById(id_campo);
    var icono = boton.querySelector('.icono_ojo');

    if (campo.type === 'password') {
        campo.type = 'text';
        icono.innerHTML = '<path d="M12 7c2.76 0 5 2.24 5 5 0 .65-.13 1.26-.36 1.83l2.92 2.92c1.51-1.26 2.7-2.89 3.43-4.75-1.73-4.39-6-7.5-11-7.5-1.4 0-2.74.25-3.98.7l2.16 2.16C10.74 7.13 11.35 7 12 7zM2 4.27l2.28 2.28.46.46C3.08 8.3 1.78 10.02 1 12c1.73 4.39 6 7.5 11 7.5 1.55 0 3.03-.3 4.38-.84l.42.42L19.73 22 21 20.73 3.27 3 2 4.27zM7.53 9.8l1.55 1.55c-.05.21-.08.43-.08.65 0 1.66 1.34 3 3 3 .22 0 .44-.03.65-.08l1.55 1.55c-.67.33-1.41.53-2.2.53-2.76 0-5-2.24-5-5 0-.79.2-1.53.53-2.2zm4.31-.78l3.15 3.15.02-.16c0-1.66-1.34-3-3-3l-.17.01z"/>';
    } else {
        campo.type = 'password';
        icono.innerHTML = '<path d="M12 4.5C7 4.5 2.73 7.61 1 12c1.73 4.39 6 7.5 11 7.5s9.27-3.11 11-7.5c-1.73-4.39-6-7.5-11-7.5zM12 17c-2.76 0-5-2.24-5-5s2.24-5 5-5 5 2.24 5 5-2.24 5-5 5zm0-8c-1.66 0-3 1.34-3 3s1.34 3 3 3 3-1.34 3-3-1.34-3-3-3z"/>';
    }
}

function mostrar_error_registro(campo, idError, mensaje) {
    if (campo) campo.classList.add('invalido');
    const elError = document.getElementById(idError);
    if (elError) {
        elError.textContent = mensaje;
        elError.classList.remove('oculto');
    }
}

function limpiar_error_registro(campo, idError) {
    if (campo) campo.classList.remove('invalido', 'valido');
    const elError = document.getElementById(idError);
    if (elError) {
        elError.textContent = '';
        elError.classList.add('oculto');
    }
}

function mostrar_alerta_registro(mensaje, tipo = 'error') {
    const alerta = document.getElementById('alerta_registro_general');
    if (!alerta) return;
    alerta.textContent = mensaje;
    alerta.classList.remove('oculto', 'exito');
    if (tipo === 'exito') alerta.classList.add('exito');
}

function limpiar_alerta_registro() {
    const alerta = document.getElementById('alerta_registro_general');
    if (!alerta) return;
    alerta.textContent = '';
    alerta.classList.add('oculto');
    alerta.classList.remove('exito');
}

async function extraer_mensaje_error_registro(respuesta, fallback) {
    const texto = await respuesta.text();
    if (!texto) return fallback;

    try {
        const json = JSON.parse(texto);
        if (json.errors) {
            const mensajes = Object.values(json.errors).flat();
            if (mensajes.length > 0) return mensajes.join(' ');
        }
        return json.message || json.title || texto;
    } catch {
        return texto;
    }
}

const formularioRegistro = document.getElementById('formulario_registro');
if (formularioRegistro) {
    const campoNombre = document.getElementById('nombre_completo');
    const campoCorreo = document.getElementById('correo_electronico');
    const campoTelefono = document.getElementById('telefono_contacto');
    const campoContrasena = document.getElementById('contrasena');
    const campoConfirmar = document.getElementById('confirmar_contrasena');
    const campoRol = document.getElementById('tipo_usuario');
    const campoAceptar = document.getElementById('aceptar_datos');
    const grupoAceptar = document.getElementById('grupo_aceptar_datos');

    campoNombre?.addEventListener('input', () => {
        limpiar_error_registro(campoNombre, 'error_reg_nombre');
        limpiar_alerta_registro();
    });

    campoCorreo?.addEventListener('input', () => {
        limpiar_error_registro(campoCorreo, 'error_reg_correo');
        limpiar_alerta_registro();
    });

    campoTelefono?.addEventListener('input', () => {
        limpiar_error_registro(campoTelefono, 'error_reg_telefono');
        limpiar_alerta_registro();
    });

    campoContrasena?.addEventListener('input', () => {
        limpiar_error_registro(campoContrasena, 'error_reg_contrasena');
        if (campoConfirmar?.value && campoContrasena.value === campoConfirmar.value) {
            limpiar_error_registro(campoConfirmar, 'error_reg_confirmar');
            campoConfirmar.classList.add('valido');
        }
        limpiar_alerta_registro();
    });

    campoConfirmar?.addEventListener('input', () => {
        limpiar_error_registro(campoConfirmar, 'error_reg_confirmar');
        if (campoConfirmar.value && campoContrasena?.value === campoConfirmar.value) {
            campoConfirmar.classList.add('valido');
        }
        limpiar_alerta_registro();
    });

    campoRol?.addEventListener('change', () => {
        limpiar_error_registro(campoRol, 'error_reg_rol');
        limpiar_alerta_registro();
    });

    campoAceptar?.addEventListener('change', () => {
        limpiar_error_registro(grupoAceptar, 'error_reg_datos');
        limpiar_alerta_registro();
    });

    formularioRegistro.addEventListener('submit', async function (e) {
        e.preventDefault();

        limpiar_alerta_registro();
        limpiar_error_registro(campoNombre, 'error_reg_nombre');
        limpiar_error_registro(campoCorreo, 'error_reg_correo');
        limpiar_error_registro(campoTelefono, 'error_reg_telefono');
        limpiar_error_registro(campoContrasena, 'error_reg_contrasena');
        limpiar_error_registro(campoConfirmar, 'error_reg_confirmar');
        limpiar_error_registro(campoRol, 'error_reg_rol');
        limpiar_error_registro(grupoAceptar, 'error_reg_datos');

        const nombre = campoNombre?.value.trim() || '';
        const correo = campoCorreo?.value.trim() || '';
        const telefono = campoTelefono?.value.trim() || '';
        const contrasena = campoContrasena?.value || '';
        const confirmarContrasena = campoConfirmar?.value || '';
        const rolValor = campoRol?.value || '';
        const aceptarDatos = Boolean(campoAceptar?.checked);

        let primerInvalido = null;

        if (!nombre) {
            mostrar_error_registro(campoNombre, 'error_reg_nombre', 'Ingresa tu nombre completo.');
            primerInvalido = primerInvalido || campoNombre;
        } else if (nombre.length < 2) {
            mostrar_error_registro(campoNombre, 'error_reg_nombre', 'El nombre debe tener al menos 2 caracteres.');
            primerInvalido = primerInvalido || campoNombre;
        }

        if (!correo) {
            mostrar_error_registro(campoCorreo, 'error_reg_correo', 'Ingresa tu correo electrónico.');
            primerInvalido = primerInvalido || campoCorreo;
        } else if (!campoCorreo.checkValidity()) {
            mostrar_error_registro(campoCorreo, 'error_reg_correo', 'Ingresa un correo electrónico válido.');
            primerInvalido = primerInvalido || campoCorreo;
        }

        const digitosTelefono = telefono.replace(/\D/g, '');
        if (!telefono) {
            mostrar_error_registro(campoTelefono, 'error_reg_telefono', 'Ingresa un número de teléfono.');
            primerInvalido = primerInvalido || campoTelefono;
        } else if (digitosTelefono.length < 7 || !/^[+\d\s()-]+$/.test(telefono)) {
            mostrar_error_registro(campoTelefono, 'error_reg_telefono', 'Ingresa un teléfono válido (mínimo 7 dígitos).');
            primerInvalido = primerInvalido || campoTelefono;
        }

        if (!contrasena) {
            mostrar_error_registro(campoContrasena, 'error_reg_contrasena', 'Ingresa una contraseña.');
            primerInvalido = primerInvalido || campoContrasena;
        } else if (contrasena.length < 8) {
            mostrar_error_registro(campoContrasena, 'error_reg_contrasena', 'La contraseña debe tener al menos 8 caracteres.');
            primerInvalido = primerInvalido || campoContrasena;
        }

        if (!confirmarContrasena) {
            mostrar_error_registro(campoConfirmar, 'error_reg_confirmar', 'Confirma tu contraseña.');
            primerInvalido = primerInvalido || campoConfirmar;
        } else if (contrasena !== confirmarContrasena) {
            mostrar_error_registro(campoConfirmar, 'error_reg_confirmar', 'Las contraseñas no coinciden.');
            primerInvalido = primerInvalido || campoConfirmar;
        }

        if (!rolValor) {
            mostrar_error_registro(campoRol, 'error_reg_rol', 'Selecciona cómo deseas registrarte.');
            primerInvalido = primerInvalido || campoRol;
        }

        if (!aceptarDatos) {
            mostrar_error_registro(grupoAceptar, 'error_reg_datos', 'Debes aceptar el tratamiento de datos personales.');
            primerInvalido = primerInvalido || campoAceptar;
        }

        if (primerInvalido) {
            mostrar_notificacion('Completa correctamente los campos marcados antes de registrarte.', 'error');
            primerInvalido.focus();
            return;
        }

        const botonSubmit = e.target.querySelector('button[type="submit"]');
        botonSubmit.disabled = true;
        botonSubmit.textContent = 'Registrando...';

        const datosRegistro = {
            nombre: nombre,
            correo: correo,
            telefono: telefono,
            contraseña: contrasena,
            idRol: Number.parseInt(rolValor, 10)
        };

        try {
            const respuesta = await fetch(`${API_BASE}/Auth/Register`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'X-App-Origin': window.location.origin
                },
                body: JSON.stringify(datosRegistro)
            });

            if (!respuesta.ok) {
                const mensajeError = await extraer_mensaje_error_registro(respuesta, 'Error al registrar usuario.');
                throw new Error(mensajeError);
            }

            mostrar_alerta_registro('¡Registro exitoso! Revisa tu correo para confirmar tu cuenta antes de iniciar sesión.', 'exito');
            mostrar_notificacion('¡Registro exitoso! Revisa tu correo para confirmar tu cuenta.', 'exito');
            formularioRegistro.reset();
            campoConfirmar?.classList.remove('valido');
        } catch (error) {
            const mensaje = error.message === 'Failed to fetch'
                ? 'No se pudo conectar con el servidor. Verifica que la API esté activa.'
                : (error.message || 'No se pudo completar el registro.');
            mostrar_alerta_registro(mensaje, 'error');
            mostrar_notificacion(mensaje, 'error');
            console.error(error);
        } finally {
            botonSubmit.disabled = false;
            botonSubmit.textContent = 'Registrarse';
        }
    });
}
