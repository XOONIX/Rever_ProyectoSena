/* ═══════════════════════════════════════════════════════════════
   REVER INMOBILIARIA — Autenticación con Google (OAuth 2.0 / GIS)
   Nomenclatura: Español + snake_case
═══════════════════════════════════════════════════════════════ */

'use strict';

(function () {
    const API_BASE_GOOGLE = globalThis.API_BASE || (globalThis.location.port === '5500' ? 'https://localhost:7015/api' : '/api');

    let configGoogleCache = null;
    let promesaScriptGis = null;
    let autenticacionEnCurso = false;

    function mostrar_mensaje_google(mensaje, tipo = 'error') {
        if (typeof mostrar_alerta_login === 'function' && document.getElementById('alerta_login_general')) {
            mostrar_alerta_login(mensaje, tipo);
            return;
        }
        if (typeof mostrar_alerta_registro === 'function' && document.getElementById('alerta_registro_general')) {
            mostrar_alerta_registro(mensaje, tipo);
            return;
        }
        if (typeof mostrar_notificacion === 'function') {
            mostrar_notificacion(mensaje, tipo);
        }
    }

    function actualizar_estado_botones_google(deshabilitado) {
        document.querySelectorAll('.boton_google').forEach((boton) => {
            boton.disabled = deshabilitado;
        });
    }

    async function obtener_config_google() {
        if (configGoogleCache) {
            return configGoogleCache;
        }

        const respuesta = await fetch(`${API_BASE_GOOGLE}/Auth/GoogleConfig`);
        if (!respuesta.ok) {
            throw new Error('No se pudo consultar la configuración de acceso con Google.');
        }

        const data = await respuesta.json();
        configGoogleCache = {
            clientId: String(data?.clientId || '').trim(),
            habilitado: Boolean(data?.habilitado && data?.clientId)
        };
        return configGoogleCache;
    }

    function cargar_script_gis() {
        if (globalThis.google?.accounts?.oauth2) {
            return Promise.resolve();
        }

        if (promesaScriptGis) {
            return promesaScriptGis;
        }

        promesaScriptGis = new Promise((resolve, reject) => {
            const existente = document.querySelector('script[src*="accounts.google.com/gsi/client"]');
            if (existente) {
                const inicio = Date.now();
                const intervalo = globalThis.setInterval(() => {
                    if (globalThis.google?.accounts?.oauth2) {
                        globalThis.clearInterval(intervalo);
                        resolve();
                    } else if (Date.now() - inicio > 8000) {
                        globalThis.clearInterval(intervalo);
                        promesaScriptGis = null;
                        reject(new Error('No se pudo cargar el servicio de Google Identity.'));
                    }
                }, 100);
                return;
            }

            const script = document.createElement('script');
            script.src = 'https://accounts.google.com/gsi/client';
            script.async = true;
            script.defer = true;
            script.onload = () => resolve();
            script.onerror = () => {
                promesaScriptGis = null;
                reject(new Error('No se pudo conectar con Google. Revisa tu conexión a internet.'));
            };
            document.head.appendChild(script);
        });

        return promesaScriptGis;
    }

    function obtener_rol_desde_token(token) {
        if (typeof obtener_usuario_actual === 'function') {
            const usuario = obtener_usuario_actual();
            if (usuario?.idRol) return usuario.idRol;
        }

        try {
            const partePayload = String(token || '').split('.')[1];
            if (!partePayload) return 3;
            const base64 = partePayload.replace(/-/g, '+').replace(/_/g, '/');
            const payload = JSON.parse(atob(base64));
            const rolRaw = payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ?? payload.role;
            return Number.parseInt(rolRaw, 10) || 3;
        } catch {
            return 3;
        }
    }

    async function enviar_token_google_al_backend(payload) {
        const respuesta = await fetch(`${API_BASE_GOOGLE}/Auth/Google`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (!respuesta.ok) {
            const texto = await respuesta.text();
            let mensaje = 'No se pudo autenticar con Google.';
            if (texto) {
                try {
                    const json = JSON.parse(texto);
                    mensaje = json.message || json.title || texto;
                } catch {
                    mensaje = texto;
                }
            }
            throw new Error(mensaje);
        }

        const resultado = await respuesta.json();
        localStorage.setItem('sesion_activa', 'true');
        localStorage.setItem('token', resultado.token);
        if (resultado.fotoPerfilUrl) {
            localStorage.setItem('foto_perfil_url', resultado.fotoPerfilUrl);
        } else {
            localStorage.removeItem('foto_perfil_url');
        }

        const idRol = obtener_rol_desde_token(resultado.token);
        const params = new URLSearchParams(globalThis.location.search);
        const volverA = params.get('volver');

        if (volverA) {
            globalThis.location.href = decodeURIComponent(volverA);
            return;
        }

        const rutas = {
            1: 'panel_administrador.html',
            2: 'publicar_inmueble.html',
            3: 'index.html'
        };
        globalThis.location.href = rutas[idRol] || 'index.html';
    }

    globalThis.mostrar_inicio_sesion_gmail = async function () {
        if (autenticacionEnCurso) {
            return;
        }

        let rolSeleccionado = null;
        let telefonoOpcional = null;

        const formRegistro = document.getElementById('formulario_registro');
        if (formRegistro) {
            const campoRol = document.getElementById('tipo_usuario');
            const campoAceptar = document.getElementById('aceptar_datos');
            const campoTelefono = document.getElementById('telefono_contacto');
            const grupoAceptar = document.getElementById('grupo_aceptar_datos');

            if (typeof limpiar_alerta_registro === 'function') limpiar_alerta_registro();
            if (typeof limpiar_error_registro === 'function') {
                limpiar_error_registro(campoRol, 'error_reg_rol');
                limpiar_error_registro(grupoAceptar, 'error_reg_datos');
            }

            if (!campoRol?.value) {
                if (typeof mostrar_error_registro === 'function') {
                    mostrar_error_registro(
                        campoRol,
                        'error_reg_rol',
                        'Selecciona si deseas registrarte como Comprador o Vendedor antes de continuar con Google.'
                    );
                } else {
                    mostrar_mensaje_google('Selecciona un rol antes de continuar con Google.', 'info');
                }
                campoRol?.focus();
                return;
            }

            if (!campoAceptar?.checked) {
                if (typeof mostrar_error_registro === 'function') {
                    mostrar_error_registro(
                        grupoAceptar,
                        'error_reg_datos',
                        'Debes aceptar el tratamiento de datos personales.'
                    );
                } else {
                    mostrar_mensaje_google('Debes aceptar el tratamiento de datos personales.', 'info');
                }
                campoAceptar?.focus();
                return;
            }

            rolSeleccionado = Number.parseInt(campoRol.value, 10);
            const tel = campoTelefono?.value.trim();
            if (tel) {
                telefonoOpcional = tel;
            }
        } else if (typeof limpiar_alerta_login === 'function') {
            limpiar_alerta_login();
        }

        autenticacionEnCurso = true;
        actualizar_estado_botones_google(true);

        try {
            const config = await obtener_config_google();
            if (!config.habilitado || !config.clientId) {
                mostrar_mensaje_google(
                    'El acceso con Google aún no está activo: falta configurar Google:ClientId en el servidor.',
                    'info'
                );
                return;
            }

            await cargar_script_gis();

            const tokenClient = globalThis.google.accounts.oauth2.initTokenClient({
                client_id: config.clientId,
                scope: 'openid email profile',
                callback: async (tokenResponse) => {
                    if (!tokenResponse || tokenResponse.error || !tokenResponse.access_token) {
                        autenticacionEnCurso = false;
                        actualizar_estado_botones_google(false);
                        if (tokenResponse?.error && tokenResponse.error !== 'access_denied') {
                            mostrar_mensaje_google('No se pudo completar el inicio con Google.', 'error');
                        }
                        return;
                    }

                    try {
                        await enviar_token_google_al_backend({
                            accessToken: tokenResponse.access_token,
                            idRol: rolSeleccionado,
                            telefono: telefonoOpcional
                        });
                    } catch (err) {
                        mostrar_mensaje_google(err.message || 'No se pudo autenticar con Google.', 'error');
                        autenticacionEnCurso = false;
                        actualizar_estado_botones_google(false);
                    }
                },
                error_callback: () => {
                    autenticacionEnCurso = false;
                    actualizar_estado_botones_google(false);
                }
            });

            tokenClient.requestAccessToken({ prompt: 'select_account' });
        } catch (error) {
            const mensaje = error.message === 'Failed to fetch'
                ? 'No se pudo conectar con el servidor. Verifica que la API esté activa.'
                : (error.message || 'No se pudo iniciar con Google.');
            mostrar_mensaje_google(mensaje, 'error');
            autenticacionEnCurso = false;
            actualizar_estado_botones_google(false);
        }
    };
})();
