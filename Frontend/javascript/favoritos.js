"use strict";

const CLAVE_FAVORITOS = "rever_favoritos_vanilla";

const inmuebles = [
  {
    id: 1,
    titulo: "Casa Rústica Acogedora",
    precio: "$250.000.000",
    ubicacion: "Bosque de Pinos, Norte",
    habitaciones: 3,
    banos: 2,
    area: "120 m²",
    operacion: "venta",
    imagen: "https://images.unsplash.com/photo-1772563139470-9232b4e435c2?w=900&q=80",
  },
  {
    id: 2,
    titulo: "Apartamento Moderno",
    precio: "$1.800.000/mes",
    ubicacion: "La Candelaria, Centro",
    habitaciones: 2,
    banos: 1,
    area: "75 m²",
    operacion: "arriendo",
    imagen: "https://images.unsplash.com/photo-1763419161907-1e00b2f883c5?w=900&q=80",
  },
  {
    id: 3,
    titulo: "Hogar Familiar Clásico",
    precio: "$320.000.000",
    ubicacion: "Santa Bárbara, Norte",
    habitaciones: 4,
    banos: 3,
    area: "200 m²",
    operacion: "venta",
    imagen: "https://images.unsplash.com/photo-1639751787355-bbc3ed1fd639?w=900&q=80",
  },
  {
    id: 4,
    titulo: "Estudio Iluminado",
    precio: "$900.000/mes",
    ubicacion: "Chapinero, Centro",
    habitaciones: 1,
    banos: 1,
    area: "45 m²",
    operacion: "arriendo",
    imagen: "https://images.unsplash.com/photo-1763743305336-013be62c41d7?w=900&q=80",
  },
  {
    id: 5,
    titulo: "Casa de Campo Serena",
    precio: "$195.000.000",
    ubicacion: "Suba, Norte",
    habitaciones: 3,
    banos: 2,
    area: "150 m²",
    operacion: "venta",
    imagen: "https://images.unsplash.com/photo-1758555226274-7b9f5c220b64?w=900&q=80",
  },
  {
    id: 6,
    titulo: "Loft Diseño Cobre",
    precio: "$2.100.000/mes",
    ubicacion: "Usaquén, Norte",
    habitaciones: 1,
    banos: 1,
    area: "60 m²",
    operacion: "arriendo",
    imagen: "https://images.unsplash.com/photo-1763419161907-1e00b2f883c5?w=900&q=80",
  },
];

let favoritos = cargar_favoritos();
let temporizador_notificacion;

const obtener = (id) => document.getElementById(id);

function cargar_favoritos() {
  try {
    const guardados = JSON.parse(localStorage.getItem(CLAVE_FAVORITOS) || "[]");
    return Array.isArray(guardados) ? guardados.filter(Number.isInteger) : [];
  } catch {
    return [];
  }
}

function guardar_favoritos() {
  localStorage.setItem(CLAVE_FAVORITOS, JSON.stringify(favoritos));
}

function icono_corazon() {
  return `
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <path d="M20.8 4.6a5.5 5.5 0 0 0-7.8 0L12 5.7l-1.1-1.1a5.5 5.5 0 0 0-7.8 7.8l1.1 1.1L12 21l7.8-7.5 1.1-1.1a5.5 5.5 0 0 0-.1-7.8Z"></path>
    </svg>`;
}

function icono_ubicacion() {
  return `
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <path d="M20 10c0 5-8 12-8 12S4 15 4 10a8 8 0 1 1 16 0Z"></path>
      <circle cx="12" cy="10" r="2.5"></circle>
    </svg>`;
}

function icono_papelera() {
  return `
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <path d="M3 6h18"></path>
      <path d="M8 6V4h8v2"></path>
      <path d="m19 6-1 14H6L5 6"></path>
      <path d="M10 11v5"></path>
      <path d="M14 11v5"></path>
    </svg>`;
}

function nombre_operacion(operacion) {
  return operacion === "venta" ? "Venta" : "Arriendo";
}

function esta_en_favoritos(id) {
  return favoritos.includes(id);
}

function renderizar_propiedades() {
  obtener("cuadricula_propiedades").innerHTML = inmuebles
    .map((inmueble) => {
      const activo = esta_en_favoritos(inmueble.id);
      return `
        <article class="tarjeta_propiedad">
          <div class="imagen_propiedad">
            <img src="${inmueble.imagen}" alt="${inmueble.titulo}" />
            <span class="etiqueta_operacion ${inmueble.operacion}">${nombre_operacion(inmueble.operacion)}</span>
            <strong class="precio_propiedad">${inmueble.precio}</strong>
            <button
              class="agregar_favorito ${activo ? "activo" : ""}"
              type="button"
              data-favorito="${inmueble.id}"
              aria-label="${activo ? "Remover de favoritos" : "Agregar a favoritos"}"
              aria-pressed="${activo}"
            >
              ${icono_corazon()}
            </button>
          </div>
          <div class="datos_propiedad">
            <h2>${inmueble.titulo}</h2>
            <p class="ubicacion">${icono_ubicacion()} ${inmueble.ubicacion}</p>
            <div class="caracteristicas">
              <span>${inmueble.habitaciones} Hab</span>
              <span>${inmueble.banos} Baños</span>
              <span>${inmueble.area}</span>
            </div>
          </div>
        </article>`;
    })
    .join("");
}

function renderizar_favoritos() {
  const seleccionados = favoritos
    .map((id) => inmuebles.find((inmueble) => inmueble.id === id))
    .filter(Boolean);
  const cantidad = seleccionados.length;
  const contador = obtener("contador_favoritos");

  contador.textContent = cantidad;
  contador.classList.toggle("oculto", cantidad === 0);
  obtener("resumen_favoritos").textContent =
    `${cantidad} ${cantidad === 1 ? "inmueble guardado" : "inmuebles guardados"}`;

  if (cantidad === 0) {
    obtener("lista_favoritos").innerHTML = `
      <div class="estado_vacio">
        <div>
          <span class="corazon_vacio">${icono_corazon()}</span>
          <h3>Aún no tienes favoritos</h3>
          <p>Guarda los inmuebles que más te gusten usando el corazón de cada publicación.</p>
          <button class="boton_explorar" id="boton_explorar" type="button">Explorar inmuebles</button>
        </div>
      </div>`;
    return;
  }

  obtener("lista_favoritos").innerHTML = `
    <div class="lista_favoritos">
      ${seleccionados
        .map(
          (inmueble) => `
          <article class="favorito">
            <div class="favorito_imagen">
              <img src="${inmueble.imagen}" alt="${inmueble.titulo}" />
              <span class="etiqueta_operacion ${inmueble.operacion}">${nombre_operacion(inmueble.operacion)}</span>
            </div>
            <div class="favorito_datos">
              <h3>${inmueble.titulo}</h3>
              <p class="ubicacion">${icono_ubicacion()} ${inmueble.ubicacion}</p>
              <p class="favorito_precio">${inmueble.precio}</p>
              <button class="boton_remover" type="button" data-remover="${inmueble.id}">
                ${icono_papelera()} Remover de favoritos
              </button>
            </div>
          </article>`,
        )
        .join("")}
    </div>`;
}

function notificar(mensaje) {
  const notificacion = obtener("notificacion");
  window.clearTimeout(temporizador_notificacion);
  notificacion.textContent = mensaje;
  notificacion.classList.remove("oculto");
  temporizador_notificacion = window.setTimeout(
    () => notificacion.classList.add("oculto"),
    3200,
  );
}

function agregar_o_remover(id) {
  if (esta_en_favoritos(id)) {
    favoritos = favoritos.filter((favorito_id) => favorito_id !== id);
    notificar("Inmueble removido correctamente de favoritos");
  } else {
    favoritos.push(id);
    notificar("Inmueble agregado correctamente a favoritos");
  }
  guardar_favoritos();
  renderizar_propiedades();
  renderizar_favoritos();
}

function remover_favorito(id) {
  favoritos = favoritos.filter((favorito_id) => favorito_id !== id);
  guardar_favoritos();
  renderizar_propiedades();
  renderizar_favoritos();
  notificar("Inmueble removido correctamente de favoritos");
}

function abrir_modal() {
  const modal = obtener("modal_favoritos");
  renderizar_favoritos();
  modal.classList.remove("oculto");
  modal.setAttribute("aria-hidden", "false");
  document.body.classList.add("modal_abierto");
  obtener("boton_cerrar_favoritos").focus();
}

function cerrar_modal() {
  const modal = obtener("modal_favoritos");
  modal.classList.add("oculto");
  modal.setAttribute("aria-hidden", "true");
  document.body.classList.remove("modal_abierto");
  obtener("boton_abrir_favoritos").focus();
}

document.addEventListener("click", (evento) => {
  const boton_favorito = evento.target.closest("[data-favorito]");
  const boton_remover = evento.target.closest("[data-remover]");

  if (boton_favorito) {
    agregar_o_remover(Number(boton_favorito.dataset.favorito));
  }

  if (boton_remover) {
    remover_favorito(Number(boton_remover.dataset.remover));
  }

  if (evento.target.closest("#boton_explorar")) {
    cerrar_modal();
  }
});

obtener("boton_abrir_favoritos").addEventListener("click", abrir_modal);
obtener("boton_cerrar_favoritos").addEventListener("click", cerrar_modal);
obtener("modal_favoritos").addEventListener("mousedown", (evento) => {
  if (evento.target === evento.currentTarget) cerrar_modal();
});

document.addEventListener("keydown", (evento) => {
  if (evento.key === "Escape" && !obtener("modal_favoritos").classList.contains("oculto")) {
    cerrar_modal();
  }
});

renderizar_propiedades();
renderizar_favoritos();
