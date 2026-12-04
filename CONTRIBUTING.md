# Guía de contribución

## Ramas

```
feature/* ─┐
           ├─►  qa  ─►  preprod  ─►  main
fix/*     ─┘
```

| Rama | Propósito | Recibe cambios de |
|---|---|---|
| `main` | Producción. Siempre estable y desplegable | `preprod` |
| `preprod` | Validación final antes de producción | `qa` |
| `qa` | Integración y pruebas funcionales | `feature/*` y `fix/*` |
| `feature/<nombre-tarea>` | Nueva funcionalidad | – |
| `fix/<descripcion-bug>` | Corrección de un bug | – |

Las ramas `main`, `preprod` y `qa` son fijas y protegidas: no se hace commit directo en ellas, todo entra por pull request.

## Flujo normal

1. Crear la rama de trabajo, una por tarea: `feature/cupo-consultas-nutricion`, `fix/cancelacion-24hs`.
2. Hacer commits con **mensajes cortos que describan el cambio**.
3. Abrir un pull request hacia `qa` y mergearlo con **Squash and merge**. La rama de trabajo se borra al mergear.
4. Cuando `qa` está validada, promover `qa → preprod` y después `preprod → main` con **Create a merge commit**.

## Fix urgentes

Un `fix/*` urgente va **directo a `main`** (merge normal). Después hay que **traerlo hacia abajo**, `main → preprod → qa`, para que esas ramas no pierdan el arreglo ni lo reintroduzcan como conflicto.

## Convenciones

- **Nombres:** minúsculas, con guiones y sin espacios.
- **Una rama, una tarea:** cada rama de trabajo cubre un solo cambio.
- **Merges:** squash hacia `qa` (un commit limpio por tarea) y merge normal entre ramas fijas (el mismo commit conserva su identidad en las tres ramas).
- **Antes de abrir el PR:** correr `dotnet test backend/ConsultasPlan.sln` y, si se tocó el frontend, `npm run build` dentro de `frontend/`.

## Nota sobre este repositorio

La política indica que las ramas de trabajo salen de `main`. En el desarrollo del challenge, cada tarea dependía de las anteriores (servicios, tests, helper de hora), por lo que las ramas salieron de `qa`, que ya tenía lo previo integrado. Es una excepción acotada a este trabajo, no un cambio de la política.
