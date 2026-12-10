/* ═══════════════════════════════════════════════════════════════
   REVER INMOBILIARIA — Autenticación con Google (Botón Oficial GIS)
   Nomenclatura: Español + snake_case
═══════════════════════════════════════════════════════════════ */

'use strict';

(function () {
    const API_BASE_GOOGLE = globalThis.API_BASE || (globalThis.location.port === '5500' ? 'https://localhost:7015/api' : '/api');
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

    function renderizar_boton_respaldo(contenedor) {
        if (!contenedor) return;
        contenedor.innerHTML = '';

        const boton = document.createElement('button');
        boton.type = 'button';
        boton.className = 'boton_google';
        boton.innerHTML = `
            <svg class="icono_google" viewBox="0 0 24 24" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
                <path d="M22.56 12.25c0-.78-.07-1.53-.2-2.25H12v4.26h5.92c-.26 1.37-1.04 2.53-2.21 3.31v2.77h3.57c2.08-1.92 3.28-4.74 3.28-8.09z" fill="#4285F4"/>
                <path d="M12 23c2.97 0 5.46-.98 7.28-2.66l-3.57-2.77c-.98.66-2.23 1.06-3.71 1.06-2.86 0-5.29-1.93-6.16-4.53H2.18v2.84C3.99 20.53 7.7 23 12 23z" fill="#34A853"/>
                <path d="M5.84 14.09c-.22-.66-.35-1.36-.35-2.09s.13-1.43.35-2.09V7.07H2.18C1.43 8.55 1 10.22 1 12s.43 3.45 1.18 4.93l2.85-2.22.81-.62z" fill="#FBBC05"/>
                <path d="M12 5.38c1.62 0 3.06.56 4.21 1.64l3.15-3.15C17.45 2.09 14.97 1 12 1 7.7 1 3.99 3.47 2.18 7.07l3.66 2.84c.87-2.6 3.3-4.53 6.16-4.53z" fill="#EA4335"/>
            </svg>
            Continuar con Google
        `;

        boton.addEventListener('click', () => {
            mostrar_mensaje_google(
                'El acceso con Google aún no está activo: falta configurar Google:ClientId en el servidor.',
                'info'
            );
        });

        contenedor.appendChild(boton);
    }

    async function obtener_config_google() {
        const respuesta = await fetch(`${API_BASE_GOOGLE}/Auth/GoogleConfig`);
        if (!respuesta.ok) {
            throw new Error('No se pudo consultar la configuración de acceso con Google.');
        }

        const data = await respuesta.json();
        return {
            clientId: String(data?.clientId || '').trim(),
            habilitado: Boolean(data?.habilitado && data?.clientId)
        };
    }

    function esperar_google_identity() {
        if (globalThis.google?.accounts?.id) {
            return Promise.resolve();
        }

        return new Promise((resolve, reject) => {
            const existente = document.querySelector('script[src*="accounts.google.com/gsi/client"]');
            if (!existente) {
                const script = document.createElement('script');
                script.src = 'https://accounts.google.com/gsi/client';
                script.async = true;
                script.defer = true;
                script.onload = () => {
                    if (globalThis.google?.accounts?.id) resolve();
                    else reject(new Error('No cargó Google Identity Services.'));
                };
                script.onerror = () => reject(new Error('No se pudo conectar con Google.'));
                document.head.appendChild(script);
                return;
            }

            let intentos = 0;
            const intervalo = globalThis.setInterval(() => {
                intentos += 1;
                if (globalThis.google?.accounts?.id) {
                    globalThis.clearInterval(intervalo);
                    resolve();
                } else if (intentos >= 50) {
                    globalThis.clearInterval(intervalo);
                    reject(new Error('No cargó Google Identity Services.'));
                }
            }, 150);
        });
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

    async function manejar_credencial_google(response) {
        if (autenticacionEnCurso || !response?.credential) {
            return;
        }

        autenticacionEnCurso = true;

        let rolSeleccionado = null;
        let telefonoOpcional = null;

        if (document.getElementById('formulario_registro')) {
            const campoRol = document.getElementById('tipo_usuario');
            const campoTelefono = document.getElementById('telefono_contacto');
            const rolNum = Number.parseInt(campoRol?.value || '', 10);
            if (rolNum === 2 || rolNum === 3) {
                rolSeleccionado = rolNum;
            }
            const tel = campoTelefono?.value.trim();
            if (tel) {
                telefonoOpcional = tel;
            }
        }

        try {
            const respuesta = await fetch(`${API_BASE_GOOGLE}/Auth/Google`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    credential: response.credential,
                    idRol: rolSeleccionado,
                    telefono: telefonoOpcional
                })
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
            const tokenJwt = resultado.token ?? resultado.Token;
            const fotoUrl = resultado.fotoPerfilUrl ?? resultado.FotoPerfilUrl;

            if (!tokenJwt) {
                throw new Error('La respuesta del servidor no incluyó un token de sesión.');
            }

            localStorage.setItem('sesion_activa', 'true');
            localStorage.setItem('token', tokenJwt);
            if (fotoUrl) {
                localStorage.setItem('foto_perfil_url', fotoUrl);
            } else {
                localStorage.removeItem('foto_perfil_url');
            }

            const idRol = obtener_rol_desde_token(tokenJwt);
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
        } catch (error) {
            const mensaje = error.message === 'Failed to fetch'
                ? 'No se pudo conectar con el servidor. Verifica que la API esté activa.'
                : (error.message || 'No se pudo autenticar con Google.');
            mostrar_mensaje_google(mensaje, 'error');
            autenticacionEnCurso = false;
        }
    }

    async function inicializar_boton_google() {
        const contenedor = document.getElementById('contenedor_boton_google');
        if (!contenedor) return;

        renderizar_boton_respaldo(contenedor);

        try {
            const config = await obtener_config_google();
            if (!config.habilitado || !config.clientId) {
                return;
            }

            await esperar_google_identity();

            globalThis.google.accounts.id.initialize({
                client_id: config.clientId,
                callback: manejar_credencial_google
            });

            const ancho = Math.min(Math.max(Math.floor(contenedor.offsetWidth || 320), 220), 400);
            contenedor.innerHTML = '';
            globalThis.google.accounts.id.renderButton(contenedor, {
                theme: 'outline',
                size: 'large',
                type: 'standard',
                shape: 'rectangular',
                text: contenedor.dataset.textoGoogle || 'signin_with',
                locale: 'es',
                width: ancho
            });
        } catch (error) {
            console.warn('Google Sign-In usando botón de respaldo:', error?.message || error);
        }
    }

    document.addEventListener('DOMContentLoaded', inicializar_boton_google);
})();
