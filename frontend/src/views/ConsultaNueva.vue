<template>
  <div class="card" style="max-width: 560px">
    <h2>Nueva consulta</h2>
    <form @submit.prevent="guardar">
      <div class="form-group">
        <label>Afiliado</label>
        <select v-model="form.afiliadoId">
          <option value="">Seleccioná un afiliado</option>
          <option v-for="a in afiliados" :key="a.id" :value="a.id">
            {{ a.nombreCompleto }} — DNI {{ a.dni }}
          </option>
        </select>
      </div>
      <div class="form-group">
        <label>Profesional</label>
        <select v-model="form.profesionalId">
          <option value="">Seleccioná un profesional</option>
          <option v-for="p in profesionales" :key="p.id" :value="p.id">
            {{ p.nombreCompleto }} — {{ p.especialidad?.nombre }}
          </option>
        </select>
      </div>
      <div class="form-group">
        <label>Modalidad</label>
        <select v-model="form.modalidad">
          <option value="Presencial">Presencial</option>
          <option value="Virtual">Virtual</option>
        </select>
      </div>
      <div class="form-group">
        <label>Fecha y hora</label>
        <input type="datetime-local" v-model="form.fechaHora" />
      </div>
      <div class="form-group">
        <label>Motivo</label>
        <input type="text" v-model="form.motivo" placeholder="Motivo de la consulta" />
      </div>

      <!-- Cupo de nutricion: solo se muestra cuando la politica aplica a lo que se esta cargando -->
      <div v-if="cupo" :class="['cupo', cupo.puedeAgendar ? 'cupo-ok' : 'cupo-agotado']">
        <strong>Cupo de nutrición presencial</strong>
        <div>
          {{ cupo.anio }}: usó {{ cupo.usadasEnElAnio }} de {{ cupo.cupoAnual }}
          (le {{ cupo.restantesEnElAnio === 1 ? 'queda' : 'quedan' }} {{ cupo.restantesEnElAnio }})
        </div>
        <div>
          Este mes: usó {{ cupo.usadasEnElMes }} de {{ cupo.cupoMensual }}
        </div>
        <div v-if="!cupo.puedeAgendar" class="cupo-motivo">{{ cupo.motivo }}</div>
      </div>

      <button type="submit" :disabled="guardando || (cupo && !cupo.puedeAgendar)">Confirmar consulta</button>
    </form>
  </div>
</template>

<script>
import { consultasApi, afiliadosApi, profesionalesApi } from '../services/api'
import { mensajeDeError } from '../services/errores'

// Id de la especialidad Nutricion. Debe coincidir con EspecialidadIds.Nutricion del backend.
const ESPECIALIDAD_NUTRICION_ID = 4

export default {
  name: 'ConsultaNueva',
  data() {
    return {
      form: {
        afiliadoId: '',
        profesionalId: '',
        modalidad: 'Presencial',
        fechaHora: '',
        motivo: ''
      },
      afiliados: [],
      profesionales: [],
      cupo: null,
      guardando: false
    }
  },
  computed: {
    // La politica de cupo solo aplica a nutricion presencial.
    aplicaCupo() {
      const profesional = this.profesionales.find(p => p.id === this.form.profesionalId)
      return !!this.form.afiliadoId
        && profesional?.especialidadId === ESPECIALIDAD_NUTRICION_ID
        && this.form.modalidad === 'Presencial'
    }
  },
  watch: {
    // Se vuelve a consultar el cupo cuando cambia cualquier dato que lo afecta.
    'form.afiliadoId': 'actualizarCupo',
    'form.profesionalId': 'actualizarCupo',
    'form.modalidad': 'actualizarCupo',
    'form.fechaHora': 'actualizarCupo'
  },
  async mounted() {
    try {
      const [aRes, pRes] = await Promise.all([afiliadosApi.getAll(), profesionalesApi.getAll()])
      this.afiliados = aRes.data
      this.profesionales = pRes.data
    } catch (error) {
      alert(mensajeDeError(error))
    }
  },
  methods: {
    async actualizarCupo() {
      if (!this.aplicaCupo) {
        this.cupo = null
        return
      }
      const afiliadoId = this.form.afiliadoId
      try {
        const res = await afiliadosApi.getCupoNutricion(afiliadoId, this.form.fechaHora || undefined)
        // Si mientras tanto el usuario cambio de afiliado, se descarta esta respuesta.
        if (afiliadoId === this.form.afiliadoId) this.cupo = res.data
      } catch {
        // El cupo es informativo: si falla, el backend igual lo valida al guardar.
        this.cupo = null
      }
    },
    async guardar() {
      if (!this.form.afiliadoId || !this.form.profesionalId || !this.form.fechaHora || !this.form.motivo.trim()) {
        alert('Completá afiliado, profesional, fecha y hora, y motivo.')
        return
      }

      this.guardando = true
      try {
        await consultasApi.create({
          afiliadoId: Number(this.form.afiliadoId),
          profesionalId: Number(this.form.profesionalId),
          modalidad: this.form.modalidad,
          fechaHora: this.form.fechaHora,
          motivo: this.form.motivo
        })
        this.$router.push('/consultas')
      } catch (error) {
        // Se muestra el motivo real: cupo agotado, horario ocupado, afiliado bloqueado, etc.
        alert(mensajeDeError(error))
      } finally {
        this.guardando = false
      }
    }
  }
}
</script>

<style scoped>
.cupo {
  margin-bottom: 18px;
  padding: 12px 14px;
  border-radius: 4px;
  font-size: 14px;
  line-height: 1.5;
}
.cupo-ok      { background: #e8f5e9; color: #1b5e20; }
.cupo-agotado { background: #fdecea; color: #b71c1c; }
.cupo-motivo  { margin-top: 6px; font-weight: 600; }
button:disabled { background: #9e9e9e; cursor: not-allowed; }
</style>
