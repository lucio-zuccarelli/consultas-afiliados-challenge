# Consultas de Afiliados

Sistema de gestión de consultas médicas para los afiliados de un plan de salud. Permite registrar afiliados, asignar consultas con profesionales de distintas especialidades y hacer seguimiento del estado de cada consulta.

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download) (o superior; el proyecto apunta a `net8.0`)
- [Node.js 18+](https://nodejs.org/)

---

## Backend

```bash
cd backend
dotnet run
```

El servidor levanta en **http://localhost:5000**.

La base de datos SQLite (`consultas.db`) se crea automáticamente en la primera ejecución junto con los datos iniciales.

> **Si ya tenías un `consultas.db` de una versión anterior**, borralo (`backend/consultas.db*`) antes de levantar la API. El esquema cambió (se agregó la tabla de especialidades) y la base se vuelve a crear sola.

**Swagger:** http://localhost:5000/swagger

---

## Frontend

```bash
cd frontend
npm install
npm run dev
```

El cliente levanta en **http://localhost:5173**.

---

## Tests

```bash
dotnet test backend/ConsultasPlan.sln
```

Los tests corren contra SQLite en memoria (el mismo motor que usa la API), por lo que no necesitan ninguna configuración.

---

## Estructura del proyecto

```
/
├── backend/     # API REST (.NET 8 · EF Core · SQLite)
│   ├── Controllers/   # Endpoints: traducen resultados a HTTP
│   ├── Services/      # Reglas de negocio (consultas, afiliados, cupo)
│   ├── Dtos/          # Datos de entrada permitidos
│   ├── Models/        # Entidades
│   ├── Data/          # DbContext y datos iniciales
│   └── Helpers/       # Hora de Argentina (UTC-3) y configuración JSON
├── frontend/    # SPA (Vue 3 · Vite)
└── tests/       # Tests unitarios (xUnit)
```

---

## API

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/consultas` | Lista las consultas, de la más reciente a la más antigua |
| GET | `/consultas/{id}` | Detalle de una consulta |
| POST | `/consultas` | Agenda una consulta (valida cupo, horarios y afiliado) |
| POST | `/consultas/{id}/cancelar` | Cancela (requiere 24 h de anticipación) |
| POST | `/consultas/{id}/atencion` | Registra la atención |
| POST | `/consultas/{id}/inasistencia` | Registra la inasistencia |
| PUT | `/consultas/{id}/estado` | Cambio de estado genérico (mismas reglas que los anteriores) |
| GET | `/afiliados` | Lista los afiliados activos |
| GET | `/afiliados/{id}` | Detalle de un afiliado |
| POST | `/afiliados` | Alta de afiliado |
| PUT | `/afiliados/{id}` | Modifica los datos personales |
| DELETE | `/afiliados/{id}` | Baja lógica (no borra la fila) |
| GET | `/afiliados/{id}/cupo-nutricion?fecha=` | Cupo de nutrición del afiliado para el año y mes de la fecha (por defecto, hoy) |
| GET | `/profesionales` | Profesionales con su sede y especialidad |
| GET | `/especialidades` | Catálogo de especialidades |
| GET | `/sedes` | Sedes |

Los errores de negocio responden `{ "mensaje": "..." }` con código 400 (regla incumplida), 404 (no existe) o 409 (conflicto). Los datos con formato inválido responden 400 con el detalle por campo.

---

## Reglas de negocio

**Estados de una consulta**

```
Pendiente  →  Confirmado  →  Cancelado | Atendido | Inasistencia
    └──────────────────────→  Cancelado | Atendido | Inasistencia
```

`Cancelado`, `Atendido` e `Inasistencia` son estados finales.

- **Cancelar:** requiere al menos 24 horas de anticipación. Es irreversible: para retomar el turno hay que pedir uno nuevo.
- **Atender:** solo consultas pasadas del año en curso. Suma 1 a `ConsultasUsadas` del afiliado.
- **Inasistencia:** solo sobre consultas pasadas.
- **Agendar:** la fecha debe ser futura, el afiliado debe estar activo y no bloqueado, y ni el profesional ni el afiliado pueden tener otra consulta a esa hora.

**Cupo de consultas de nutrición** — el plan incluye **6 por año, no más de 1 por mes**, sin acumulación, y aplica **solo a consultas presenciales**. Cuentan las consultas `Pendiente`, `Confirmado`, `Atendido` e `Inasistencia`; `Cancelado` libera el cupo.

**Hora del sistema:** todo el sistema usa la hora de Argentina (UTC-3).

---

## Flujo de trabajo

El repositorio sigue un flujo de ramas `feature/*` y `fix/*` → `qa` → `preprod` → `main`. Los detalles están en [CONTRIBUTING.md](CONTRIBUTING.md).
