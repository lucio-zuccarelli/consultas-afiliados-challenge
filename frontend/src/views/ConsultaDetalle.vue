<template>
  <div>
    <router-link to="/consultas" style="font-size:14px; color:#1a73e8">← Volver a consultas</router-link>
    <div v-if="consulta" class="card" style="margin-top: 20px; max-width: 560px">
      <h2>Consulta #{{ consulta.id }}</h2>
      <div class="detail-row"><span class="label">Afiliado</span><span>{{ consulta.afiliado?.nombreCompleto }}</span></div>
      <div class="detail-row"><span class="label">DNI</span><span>{{ consulta.afiliado?.dni }}</span></div>
      <div class="detail-row"><span class="label">Profesional</span><span>{{ consulta.profesional?.nombreCompleto }}</span></div>
      <div class="detail-row"><span class="label">Especialidad</span><span>{{ consulta.profesional?.especialidad?.nombre }}</span></div>
      <div class="detail-row"><span class="label">Fecha y hora</span><span>{{ formatFecha(consulta.fechaHora) }}</span></div>
      <div class="detail-row"><span class="label">Modalidad</span><span>{{ consulta.modalidad }}</span></div>
      <div class="detail-row"><span class="label">Estado</span><span>{{ consulta.estado }}</span></div>
      <div class="detail-row"><span class="label">Motivo</span><span>{{ consulta.motivo }}</span></div>

      <!-- Estados finales: no hay nada que hacer -->
      <p v-if="!estadosPosibles.length" class="aviso">
        La consulta está en un estado final ({{ consulta.estado }}) y ya no puede modificarse.
      </p>

      <template v-else>
        <div style="margin-top: 24px">
          <div class="form-group">
            <label>Cambiar estado</label>
            <select v-model="nuevoEstado">
              <option v-for="e in estadosPosibles" :key="e" :value="e">{{ e }}</option>
            </select>
          </div>
          <button @click="cambiarEstado" style="margin-bottom: 16px">Actualizar estado</button>
        </div>

        <div style="display: flex; gap: 10px">
          <button @click="registrarAtencion">Registrar atención</button>
          <button class="btn-danger" @click="cancelar">Cancelar consulta</button>
          <button @click="marcarInasistencia">Marcar inasistencia</button>
        </div>
      </template>
    </div>
    <p v-else>Cargando...</p>
  </div>
</template>

<script>
import { consultasApi } from '../services/api'
import { mensajeDeError } from '../services/errores'

// Estados a los que puede pasar una consulta. Refleja las reglas del backend,
// que es quien las valida: esto solo evita ofrecer opciones que seguro fallarian.
const TRANSICIONES = {
  Pendiente: ['Confirmado', 'Cancelado', 'Atendido', 'Inasistencia'],
  Confirmado: ['Cancelado', 'Atendido', 'Inasistencia']
}

export default {
  name: 'ConsultaDetalle',
  data() {
    return {
      consulta: null,
      nuevoEstado: ''
    }
  },
  computed: {
    estadosPosibles() {
      return TRANSICIONES[this.consulta?.estado] ?? []
    }
  },
  async mounted() {
    try {
      const res = await consultasApi.getById(this.$route.params.id)
      this.actualizar(res.data)
    } catch (error) {
      alert(mensajeDeError(error))
    }
  },
  methods: {
    formatFecha(fecha) {
      return new Date(fecha).toLocaleString('es-AR')
    },
    // Reemplaza la consulta mostrada y reubica el selector en una opcion valida.
    actualizar(consulta) {
      this.consulta = consulta
      this.nuevoEstado = this.estadosPosibles[0] ?? ''
    },
    // Ejecuta una accion contra la API, muestra el error del backend si falla
    // y refresca la pantalla con la consulta actualizada si sale bien.
    async ejecutar(accion) {
      try {
        const res = await accion()
        this.actualizar(res.data)
      } catch (error) {
        alert(mensajeDeError(error))
      }
    },
    cambiarEstado() {
      return this.ejecutar(() => consultasApi.actualizarEstado(this.consulta.id, { estado: this.nuevoEstado }))
    },
    registrarAtencion() {
      return this.ejecutar(() => consultasApi.registrarAtencion(this.consulta.id))
    },
    cancelar() {
      if (!confirm('¿Cancelar la consulta? La cancelación no se puede deshacer.')) return
      return this.ejecutar(() => consultasApi.cancelar(this.consulta.id))
    },
    marcarInasistencia() {
      return this.ejecutar(() => consultasApi.marcarInasistencia(this.consulta.id))
    }
  }
}
</script>

<style scoped>
.detail-row {
  display: flex;
  padding: 10px 0;
  border-bottom: 1px solid #f0f0f0;
  font-size: 14px;
}
.label {
  width: 130px;
  font-weight: 600;
  color: #666;
  flex-shrink: 0;
}
.aviso {
  margin-top: 20px;
  padding: 10px 14px;
  background: #f0f4f8;
  border-radius: 4px;
  font-size: 14px;
  color: #555;
}
</style>
