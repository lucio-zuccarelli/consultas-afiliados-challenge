/**
 * Convierte un error de axios en un texto para mostrarle al usuario.
 *
 * El backend responde de dos formas:
 *   - Reglas de negocio:  { mensaje: "El profesional ya tiene una consulta en ese horario." }
 *   - Datos invalidos:    { errors: { Campo: ["mensaje 1", "mensaje 2"] } }
 * Si no hay respuesta (servidor apagado, sin red) se informa que no hay conexion.
 */
export function mensajeDeError(error) {
  if (!error?.response) return 'No se pudo conectar con el servidor.'

  const data = error.response.data
  if (data?.mensaje) return data.mensaje
  if (data?.errors) return Object.values(data.errors).flat().join('\n')

  return 'Error al procesar la solicitud.'
}
