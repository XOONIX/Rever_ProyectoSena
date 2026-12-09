var API_BASE = globalThis.API_BASE || (globalThis.location.port === '5500' ? 'https://localhost:7015/api' : '/api');

const DURACION_ENLACE_RECUP = 15 * 60;

const estadoRecuperacion = {
    vista: 'correo',
    correo: '',
    token: '',
    segundosRestantes: DURACION_ENLACE_RECUP,
    temporizador: null
};

const obtenerRecup = (id) => document.getElementById(id);

function mostrar_carga_recup(texto) {
    const textoCarga = obtenerRecup('texto_carga');
    const overlay = obtenerRecup('overlay_carga_recup');
    if (textoCarga) textoCarga.textContent = texto;
    if (overlay) overlay.classList.remove('oculto');
}

function ocultar_carga_recup() {
    const overlay = obtenerRecup('overlay_carga_recup');
    if (overlay) overlay.classList.add('oculto');
}

function mostrar_error_recup(id, mensaje) {
    const elemento = obtenerRecup(id);
    if (!elemento) return;
    elemento.textContent = mensaje;
    elemento.classList.remove('oculto');
}

function limpiar_error_recup(id) {
    const elemento = obtenerRecup(id);
    if (!elemento) return;
    elemento.textContent = '';
    elemento.classList.add('oculto');
}

function detener_temporizador_recup() {
    if (estadoRecuperacion.temporizador) {
        globalThis.clearInterval(estadoRecuperacion.temporizador);
        estadoRecuperacion.temporizador = null;
    }
}

function renderizar_tiempo_recup() {
    const tiempoEl = obtenerRecup('tiempo_codigo');
    const contadorEl = obtenerRecup('contador');
    if (!tiempoEl || !contadorEl) return;

    const minutos = String(Math.floor(estadoRecuperacion.segundosRestantes / 60)).padStart(2, '0');
    const segundos = String(estadoRecuperacion.segundosRestantes % 60).padStart(2, '0');
    tiempoEl.textContent = `${minutos}:${segundos}`;
    contadorEl.classList.toggle('vencido', estadoRecuperacion.segundosRestantes === 0);
}

function iniciar_temporizador_recup() {
    detener_temporizador_recup();
    estadoRecuperacion.segundosRestantes = DURACION_ENLACE_RECUP;
    renderizar_tiempo_recup();
    estadoRecuperacion.temporizador = globalThis.setInterval(() => {
        estadoRecuperacion.segundosRestantes = Math.max(0, estadoRecuperacion.segundosRestantes - 1);
        renderizar_tiempo_recup();
        if (estadoRecuperacion.segundosRestantes === 0) detener_temporizador_recup();
    }, 1000);
}

function actualizar_progreso_recup(vista) {
    const seccion = obtenerRecup('seccion_recuperacion');
    if (!seccion) return;

    const orden = ['correo', 'enviado', 'contrasena'];
    const indiceActual = vista === 'exito' ? orden.length : orden.indexOf(vista);

    seccion.querySelectorAll('[data-indicador]').forEach((paso, indice) => {
        paso.classList.toggle('activo', indice === indiceActual);
        paso.classList.toggle('completado', indice < indiceActual);
    });

    const barraProgreso = seccion.querySelector('.progreso');
    if (barraProgreso) {
        barraProgreso.classList.toggle('oculto', vista === 'exito');
    }
}

function cambiar_vista_recup(nombre) {
    const seccion = obtenerRecup('seccion_recuperacion');
    if (!seccion) return;

    seccion.querySelectorAll('.vista').forEach((vista) => vista.classList.remove('activa'));
    const vistaDestino = obtenerRecup(`vista_${nombre}`);
    if (vistaDestino) vistaDestino.classList.add('activa');

    estadoRecuperacion.vista = nombre;
    actualizar_progreso_recup(nombre);
    globalThis.scrollTo({ top: 0, behavior: 'smooth' });
}

function volver_a_login(correoPrefill = '') {
    detener_temporizador_recup();
    const seccionLogin = obtenerRecup('seccion_login');
    const seccionRecup = obtenerRecup('seccion_recuperacion');
    if (seccionRecup) seccionRecup.classList.add('oculto');
    if (seccionLogin) seccionLogin.classList.remove('oculto');

    const campoCorreoLogin = obtenerRecup('correo_electronico');
    if (campoCorreoLogin) {
        if (correoPrefill) campoCorreoLogin.value = correoPrefill;
        campoCorreoLogin.focus();
    }
}

async function leer_mensaje_respuesta(respuesta, fallback) {
    const texto = await respuesta.text();
    if (!texto) return fallback;

    try {
        const json = JSON.parse(texto);
        if (json.errors) {
            const primerCampo = Object.values(json.errors)[0];
            if (Array.isArray(primerCampo) && primerCampo.length > 0) {
                return primerCampo[0];
            }
        }
        return json.message || json.title || texto;
    } catch {
        return texto;
    }
}

async function solicitar_recuperacion_api(correo) {
    return fetch(`${API_BASE}/Auth/ForgotPassword`, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'X-App-Origin': globalThis.location.origin
        },
        body: JSON.stringify({ correo })
    });
}

const MENSAJE_ENVIO_RECUP_POR_DEFECTO =
    'Enlace enviado. Revisa tu bandeja de entrada y correo no deseado, y haz clic en el botón del correo para continuar.';

function actualizar_alerta_envio_recup(mensaje, esError = false) {
    const alertaEnvio = document.querySelector('#vista_enviado .alerta_envio');
    const textoAlerta = alertaEnvio?.querySelector('span');
    if (!alertaEnvio || !textoAlerta) return;

    textoAlerta.textContent = mensaje;
    alertaEnvio.classList.toggle('error', esError);
}

async function enviar_solicitud_recuperacion(evento) {
    evento.preventDefault();
    const campoCorreo = obtenerRecup('correo_recuperacion');
    if (!campoCorreo) return;

    const correo = campoCorreo.value.trim().toLowerCase();
    campoCorreo.classList.remove('invalido');
    limpiar_error_recup('error_correo');

    if (!correo) {
        campoCorreo.classList.add('invalido');
        mostrar_error_recup('error_correo', 'Ingresa el correo relacionado con tu cuenta.');
        campoCorreo.focus();
        return;
    }

    if (!campoCorreo.checkValidity()) {
        campoCorreo.classList.add('invalido');
        mostrar_error_recup('error_correo', 'Ingresa un correo electrónico válido.');
        campoCorreo.focus();
        return;
    }

    mostrar_carga_recup('Enviando enlace de recuperación...');
    try {
        const respuesta = await solicitar_recuperacion_api(correo);
        const mensaje = await leer_mensaje_respuesta(
            respuesta,
            'No se pudo procesar la solicitud de recuperación.'
        );

        if (!respuesta.ok) {
            campoCorreo.classList.add('invalido');
            mostrar_error_recup('error_correo', mensaje);
            campoCorreo.focus();
            return;
        }

        estadoRecuperacion.correo = correo;
        const correoDestino = obtenerRecup('correo_destino');
        if (correoDestino) correoDestino.textContent = correo;

        actualizar_alerta_envio_recup(MENSAJE_ENVIO_RECUP_POR_DEFECTO, false);
        iniciar_temporizador_recup();
        cambiar_vista_recup('enviado');
    } catch (error) {
        console.error(error);
        const mensajeError = 'Error de conexión al enviar el enlace de recuperación.';
        mostrar_error_recup('error_correo', mensajeError);
    } finally {
        ocultar_carga_recup();
    }
}

async function reenviar_correo_recuperacion() {
    if (!estadoRecuperacion.correo) {
        cambiar_vista_recup('correo');
        return;
    }

    mostrar_carga_recup('Enviando un enlace nuevo...');
    try {
        const respuesta = await solicitar_recuperacion_api(estadoRecuperacion.correo);
        const mensaje = await leer_mensaje_respuesta(
            respuesta,
            'No se pudo reenviar el enlace de recuperación.'
        );

        if (!respuesta.ok) {
            actualizar_alerta_envio_recup(mensaje, true);
            return;
        }

        iniciar_temporizador_recup();
        actualizar_alerta_envio_recup('Enviamos un enlace nuevo a tu correo.', false);
    } catch (error) {
        console.error(error);
        actualizar_alerta_envio_recup('Error de conexión al reenviar el enlace.', true);
    } finally {
        ocultar_carga_recup();
    }
}

function actualizar_estado_contrasena_recup() {
    const campoNueva = obtenerRecup('nueva_contrasena');
    const campoConfirmar = obtenerRecup('confirmar_contrasena_recup');
    const botonConfirmar = obtenerRecup('boton_confirmar');
    if (!campoNueva || !campoConfirmar || !botonConfirmar) return;

    const nueva = campoNueva.value;
    const confirmar = campoConfirmar.value;

    botonConfirmar.disabled = !nueva || !confirmar;
    campoConfirmar.classList.remove('invalido', 'valido');
    campoNueva.classList.remove('invalido');
    limpiar_error_recup('error_contrasena');

    if (confirmar && nueva === confirmar) {
        campoConfirmar.classList.add('valido');
    }
}

async function actualizar_contrasena_recuperacion(evento) {
    evento.preventDefault();
    const campoNueva = obtenerRecup('nueva_contrasena');
    const campoConfirmar = obtenerRecup('confirmar_contrasena_recup');
    if (!campoNueva || !campoConfirmar) return;

    const nueva = campoNueva.value;
    const confirmar = campoConfirmar.value;

    campoNueva.classList.remove('invalido');
    campoConfirmar.classList.remove('invalido');
    limpiar_error_recup('error_contrasena');

    if (!estadoRecuperacion.correo || !estadoRecuperacion.token) {
        const msgInvalido = 'El enlace de recuperación es inválido o incompleto. Solicita uno nuevo.';
        mostrar_error_recup('error_contrasena', msgInvalido);
        return;
    }

    if (nueva.length < 8) {
        campoNueva.classList.add('invalido');
        mostrar_error_recup('error_contrasena', 'La nueva contraseña debe tener al menos 8 caracteres.');
        campoNueva.focus();
        return;
    }

    if (nueva !== confirmar) {
        campoConfirmar.classList.remove('valido');
        campoConfirmar.classList.add('invalido');
        mostrar_error_recup('error_contrasena', 'Las contraseñas no coinciden.');
        campoConfirmar.focus();
        return;
    }

    mostrar_carga_recup('Actualizando tu contraseña...');
    try {
        const respuesta = await fetch(`${API_BASE}/Auth/ResetPassword`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                correo: estadoRecuperacion.correo,
                token: estadoRecuperacion.token,
                nuevaContraseña: nueva
            })
        });

        const mensaje = await leer_mensaje_respuesta(
            respuesta,
            'No se pudo actualizar la contraseña.'
        );

        if (!respuesta.ok) {
            mostrar_error_recup('error_contrasena', mensaje);
            return;
        }

        const correoConfirmado = obtenerRecup('correo_confirmado');
        if (correoConfirmado) correoConfirmado.textContent = estadoRecuperacion.correo;

        estadoRecuperacion.token = '';
        cambiar_vista_recup('exito');
    } catch (error) {
        console.error(error);
        const mensajeError = 'Error de conexión al restablecer la contraseña.';
        mostrar_error_recup('error_contrasena', mensajeError);
    } finally {
        ocultar_carga_recup();
    }
}

function alternar_visibilidad_recup(boton) {
    const campo = obtenerRecup(boton.dataset.password);
    if (!campo) return;

    const estabaVisible = campo.type === 'text';
    campo.type = estabaVisible ? 'password' : 'text';
    boton.setAttribute(
        'aria-label',
        estabaVisible ? 'Mostrar contraseña' : 'Ocultar contraseña'
    );
}

function inicializar_recuperacion() {
    const seccionRecup = obtenerRecup('seccion_recuperacion');
    if (!seccionRecup) return;

    const formCorreo = obtenerRecup('formulario_correo');
    const formContrasena = obtenerRecup('formulario_contrasena');
    const botonReenviar = obtenerRecup('boton_reenviar');
    const campoNueva = obtenerRecup('nueva_contrasena');
    const campoConfirmar = obtenerRecup('confirmar_contrasena_recup');
    const botonExitoLogin = obtenerRecup('boton_volver_login_exito');

    if (formCorreo) formCorreo.addEventListener('submit', enviar_solicitud_recuperacion);
    if (formContrasena) formContrasena.addEventListener('submit', actualizar_contrasena_recuperacion);
    if (botonReenviar) botonReenviar.addEventListener('click', reenviar_correo_recuperacion);
    if (campoNueva) campoNueva.addEventListener('input', actualizar_estado_contrasena_recup);
    if (campoConfirmar) campoConfirmar.addEventListener('input', actualizar_estado_contrasena_recup);
    if (botonExitoLogin) {
        botonExitoLogin.addEventListener('click', () => volver_a_login(estadoRecuperacion.correo));
    }

    seccionRecup.querySelectorAll("[data-volver='login']").forEach((boton) => {
        boton.addEventListener('click', () => volver_a_login());
    });

    seccionRecup.querySelectorAll("[data-volver='correo']").forEach((boton) => {
        boton.addEventListener('click', () => {
            detener_temporizador_recup();
            cambiar_vista_recup('correo');
            globalThis.setTimeout(() => obtenerRecup('correo_recuperacion')?.focus(), 80);
        });
    });

    seccionRecup.querySelectorAll('[data-password]').forEach((boton) => {
        boton.addEventListener('click', () => alternar_visibilidad_recup(boton));
    });
}

function mostrar_alerta_login(mensaje, tipo = 'error') {
    const alerta = obtenerRecup('alerta_login_general');
    if (!alerta) return;
    alerta.textContent = mensaje;
    alerta.classList.remove('oculto', 'exito', 'info');
    if (tipo === 'exito' || tipo === 'info') {
        alerta.classList.add(tipo);
    }
}

function limpiar_alerta_login() {
    const alerta = obtenerRecup('alerta_login_general');
    if (!alerta) return;
    alerta.textContent = '';
    alerta.classList.add('oculto');
    alerta.classList.remove('exito', 'info');
}

function establecer_error_campo_login(campo, idError, mensaje) {
    if (campo) campo.classList.add('invalido');
    mostrar_error_recup(idError, mensaje);
}

function limpiar_error_campo_login(campo, idError) {
    if (campo) campo.classList.remove('invalido');
    limpiar_error_recup(idError);
}

const formularioLogin = document.querySelector('.formulario_login');
if (formularioLogin) {
    const campoCorreoLogin = obtenerRecup('correo_electronico');
    const campoContrasenaLogin = obtenerRecup('contrasena');

    campoCorreoLogin?.addEventListener('input', () => {
        limpiar_error_campo_login(campoCorreoLogin, 'error_login_correo');
        limpiar_alerta_login();
    });

    campoContrasenaLogin?.addEventListener('input', () => {
        limpiar_error_campo_login(campoContrasenaLogin, 'error_login_contrasena');
        limpiar_alerta_login();
    });

    formularioLogin.addEventListener('submit', async (e) => {
        e.preventDefault();

        limpiar_alerta_login();
        limpiar_error_campo_login(campoCorreoLogin, 'error_login_correo');
        limpiar_error_campo_login(campoContrasenaLogin, 'error_login_contrasena');

        const correo = campoCorreoLogin?.value.trim() || '';
        const contrasena = campoContrasenaLogin?.value || '';
        let primerCampoInvalido = null;

        if (!correo) {
            establecer_error_campo_login(campoCorreoLogin, 'error_login_correo', 'Ingresa tu correo electrónico.');
            primerCampoInvalido = primerCampoInvalido || campoCorreoLogin;
        } else if (!campoCorreoLogin.checkValidity()) {
            establecer_error_campo_login(campoCorreoLogin, 'error_login_correo', 'Ingresa un correo electrónico válido.');
            primerCampoInvalido = primerCampoInvalido || campoCorreoLogin;
        }

        if (!contrasena.trim()) {
            establecer_error_campo_login(campoContrasenaLogin, 'error_login_contrasena', 'Ingresa tu contraseña.');
            primerCampoInvalido = primerCampoInvalido || campoContrasenaLogin;
        }

        if (primerCampoInvalido) {
            primerCampoInvalido.focus();
            return;
        }

        const botonSubmit = e.target.querySelector('button[type="submit"]');
        botonSubmit.disabled = true;
        botonSubmit.textContent = 'Ingresando...';

        const datos = {
            correo: correo,
            contraseña: contrasena
        };

        try {
            const response = await fetch(`${API_BASE}/Auth/Login`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(datos)
            });

            if (!response.ok) {
                const mensajeError = await leer_mensaje_respuesta(response, 'No se pudo iniciar sesión.');
                throw new Error(mensajeError);
            }

            // 1. Convierte la respuesta en JSON para sacar el token
            const resultado = await response.json();

            // 2. Guardar el token y foto de perfil en el almacenamiento local
            localStorage.setItem('sesion_activa', 'true');
            localStorage.setItem('token', resultado.token);
            if (resultado.fotoPerfilUrl) {
                localStorage.setItem('foto_perfil_url', resultado.fotoPerfilUrl);
            } else {
                localStorage.removeItem('foto_perfil_url');
            }

            // 3. datos del usuario usando el token guardado
            const usuario = obtener_usuario_actual();

            const params = new URLSearchParams(globalThis.location.search);
            const volver_a = params.get('volver');

            if (volver_a) {
                globalThis.location.href = decodeURIComponent(volver_a);
            } else {
                const rutas = {
                    1: 'panel_administrador.html', // administrador
                    2: 'publicar_inmueble.html',   // vendedor
                    3: 'index.html'                // comprador
                };
                globalThis.location.href = rutas[usuario?.idRol] || 'index.html';
            }
        } catch (error) {
            const mensaje = error.message === 'Failed to fetch'
                ? 'No se pudo conectar con el servidor. Verifica que la API esté activa.'
                : (error.message || 'No se pudo iniciar sesión.');
            mostrar_alerta_login(mensaje, 'error');

            const mensajeLower = mensaje.toLowerCase();
            if (mensajeLower.includes('correo') || mensajeLower.includes('cuenta') || mensajeLower.includes('registrado') || mensajeLower.includes('confirmar')) {
                if (campoCorreoLogin) {
                    campoCorreoLogin.classList.add('invalido');
                    campoCorreoLogin.focus();
                }
            } else if (mensajeLower.includes('contraseña')) {
                if (campoContrasenaLogin) {
                    campoContrasenaLogin.classList.add('invalido');
                    campoContrasenaLogin.focus();
                }
            }

            console.error(error);
            botonSubmit.disabled = false;
            botonSubmit.textContent = 'Iniciar Sesión';
        }
    });
}

document.addEventListener('DOMContentLoaded', () => {
    inicializar_recuperacion();

    const urlParams = new URLSearchParams(globalThis.location.search);
    const emailParam = urlParams.get('email');
    const tokenParam = urlParams.get('token');
    const esReset = urlParams.get('reset') === 'true' || (Boolean(emailParam) && Boolean(tokenParam));

    if (urlParams.get('confirmed') === 'true') {
        mostrar_alerta_login('¡Tu cuenta ha sido activada con éxito! Ya puedes iniciar sesión.', 'exito');
        globalThis.history.replaceState({}, document.title, globalThis.location.pathname);
    } else if (urlParams.get('already_confirmed') === 'true') {
        mostrar_alerta_login('Tu cuenta ya estaba activada. Ya puedes iniciar sesión.', 'exito');
        globalThis.history.replaceState({}, document.title, globalThis.location.pathname);
    } else if (urlParams.get('error') === 'invalid_token') {
        mostrar_alerta_login('El enlace de confirmación no es válido o ya expiró.', 'error');
        globalThis.history.replaceState({}, document.title, globalThis.location.pathname);
    } else if (urlParams.get('error') === 'expired_token') {
        mostrar_alerta_login('El enlace de confirmación expiró (vigencia de 15 minutos). Solicita un nuevo registro.', 'error');
        globalThis.history.replaceState({}, document.title, globalThis.location.pathname);
    } else if (esReset && emailParam && tokenParam) {
        estadoRecuperacion.correo = emailParam;
        estadoRecuperacion.token = tokenParam;
        globalThis.history.replaceState({}, document.title, globalThis.location.pathname);

        const seccionLogin = obtenerRecup('seccion_login');
        const seccionRecup = obtenerRecup('seccion_recuperacion');
        if (seccionLogin) seccionLogin.classList.add('oculto');
        if (seccionRecup) seccionRecup.classList.remove('oculto');

        const campoNueva = obtenerRecup('nueva_contrasena');
        const campoConfirmar = obtenerRecup('confirmar_contrasena_recup');
        if (campoNueva) campoNueva.value = '';
        if (campoConfirmar) campoConfirmar.value = '';
        actualizar_estado_contrasena_recup();
        cambiar_vista_recup('contrasena');
        globalThis.setTimeout(() => campoNueva?.focus(), 80);
    } else if (urlParams.get('recuperar') === 'true') {
        globalThis.history.replaceState({}, document.title, globalThis.location.pathname);
        mostrar_olvidaste_contrasena();
    }
});

if (typeof globalThis.mostrar_inicio_sesion_gmail !== 'function') {
    globalThis.mostrar_inicio_sesion_gmail = function () {
        const mensaje = 'Cargando acceso con Google...';
        if (obtenerRecup('alerta_login_general')) {
            mostrar_alerta_login(mensaje, 'info');
            return;
        }
        if (typeof mostrar_alerta_registro === 'function' && document.getElementById('alerta_registro_general')) {
            mostrar_alerta_registro(mensaje, 'info');
            return;
        }
        if (typeof mostrar_notificacion === 'function') {
            mostrar_notificacion(mensaje, 'info');
        }
    };
}

function mostrar_olvidaste_contrasena() {
    const seccionLogin = obtenerRecup('seccion_login');
    const seccionRecup = obtenerRecup('seccion_recuperacion');

    if (!seccionRecup) {
        globalThis.location.href = 'login.html?recuperar=true';
        return;
    }

    detener_temporizador_recup();
    if (seccionLogin) seccionLogin.classList.add('oculto');
    seccionRecup.classList.remove('oculto');

    limpiar_error_recup('error_correo');
    limpiar_error_recup('error_contrasena');

    const campoCorreoLogin = obtenerRecup('correo_electronico');
    const campoCorreoRecup = obtenerRecup('correo_recuperacion');
    if (campoCorreoRecup) {
        campoCorreoRecup.classList.remove('invalido');
        if (!campoCorreoRecup.value && campoCorreoLogin?.value) {
            campoCorreoRecup.value = campoCorreoLogin.value.trim();
        }
    }

    cambiar_vista_recup('correo');
    globalThis.setTimeout(() => campoCorreoRecup?.focus(), 80);
}
/*se agrega el código para el inicio de sesión con Google */

const CLIENT_ID_GOOGLE = "306426708153-43gnd5v81ckero6s3bldeu6cbhm91jrr.apps.googleusercontent.com";
const URL_API_GOOGLE = "http://localhost:7015/api/auth/google";

function renderizar_boton_google() {
    google.accounts.id.initialize({
        client_id: CLIENT_ID_GOOGLE,
        callback: manejar_respuesta_google
    });

    google.accounts.id.renderButton(
        document.getElementById("boton_google_login"),
        {
            theme: "outline",
            size: "large",
            text: "signin_with"
        }
    );
}

window.addEventListener("DOMContentLoaded", () => {
    if (window.google?.accounts?.id) {
        renderizar_boton_google();
        return;
    }

    let intentos = 0;
    const intervalo = setInterval(() => {
        intentos++;
        if (window.google?.accounts?.id) {
            clearInterval(intervalo);
            renderizar_boton_google();
        } else if (intentos >= 25) {
            clearInterval(intervalo);
            console.error("No cargó Google Identity Services.");
        }
    }, 150);
});

async function manejar_respuesta_google(response) {
    if (!response || !response.credential) {
        console.error("No se recibió credential de Google.");
        return;
    }

    try {
        const respuesta = await fetch(URL_API_GOOGLE, {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                credential: response.credential
            })
        });

        if (!respuesta.ok) {
            const mensaje_error = await respuesta.text();
            console.error("Error del backend en /api/auth/google:", mensaje_error);
            alert(mensaje_error || "No se pudo iniciar sesión con Google.");
            return;
        }

        const datos_sesion = await respuesta.json();
        const token_jwt = datos_sesion.token ?? datos_sesion.Token;
        const foto_url = datos_sesion.fotoPerfilUrl ?? datos_sesion.FotoPerfilUrl;

        if (!token_jwt) {
            console.error("La respuesta no incluyó un JWT:", datos_sesion);
            return;
        }

        localStorage.setItem("token", token_jwt);
        if (foto_url) {
            localStorage.setItem("foto_perfil_url", foto_url);
        }

        // Cambia esta ruta por la página principal a la que redirige tu login normal
        window.location.href = "index.html";
    } catch (error) {
        console.error("Error de red al conectar con el backend:", error);
    }
}