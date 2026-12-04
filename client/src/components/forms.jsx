import { useState } from 'react'
import { CalendarCheck, ListChecks, Pencil, Save, Target } from 'lucide-react'
import Modal from './Modal'
import { toDateInput } from '../utils/format'

// Limits are the same as in the domain classes (Goal.NameMaxLength etc.).
const NAME_MAX = 100
const TEXT_MAX = 500
const REWARD_MAX = 9999.99

function ModalForm({ title, icon, onClose, onSubmit, busy, error, children, submitLabel }) {
  const formId = 'modal-form'
  return (
    <Modal
      title={title}
      icon={icon}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn btn--ghost" onClick={onClose} disabled={busy}>Atšaukti</button>
          <button type="submit" form={formId} className="btn" disabled={busy}>
            <Save size={18} /> {busy ? 'Saugoma...' : submitLabel}
          </button>
        </>
      }
    >
      <form id={formId} className="form" onSubmit={onSubmit} noValidate>
        {children}
        {error && <p className="field__error" role="alert">{error}</p>}
      </form>
    </Modal>
  )
}

/** Runs the async save; shows the server's validation message inside the modal on failure. */
function useSubmit(onSave, onClose) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  const run = async (data) => {
    setBusy(true)
    setError('')
    try {
      await onSave(data)
      onClose()
    } catch (err) {
      setError(err.message)
      setBusy(false)
    }
  }

  return { busy, error, setError, run }
}

function TextArea({ id, label, value, onChange, placeholder }) {
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <textarea id={id} className="input" value={value} maxLength={TEXT_MAX} placeholder={placeholder}
        onChange={(event) => onChange(event.target.value)} />
      <span className="field__hint">{value.length} / {TEXT_MAX}</span>
    </div>
  )
}

// ---------------- Goal ----------------
export function GoalFormModal({ goal, onSave, onClose }) {
  const [name, setName] = useState(goal?.name ?? '')
  const [description, setDescription] = useState(goal?.description ?? '')
  const { busy, error, setError, run } = useSubmit(onSave, onClose)

  const submit = (event) => {
    event.preventDefault()
    if (!name.trim()) return setError('Įveskite tikslo pavadinimą.')
    run({ name: name.trim(), description: description.trim() || null })
  }

  return (
    <ModalForm title={goal ? 'Redaguoti tikslą' : 'Naujas tikslas'} icon={goal ? Pencil : Target}
      onClose={onClose} onSubmit={submit} busy={busy} error={error} submitLabel={goal ? 'Išsaugoti' : 'Sukurti'}>
      <div className="field">
        <label htmlFor="goal-name">Pavadinimas</label>
        <input id="goal-name" className="input" value={name} maxLength={NAME_MAX}
          placeholder="pvz. Perskaityti 24 knygas per metus" onChange={(event) => setName(event.target.value)} />
      </div>
      <TextArea id="goal-description" label="Aprašymas" value={description} onChange={setDescription}
        placeholder="Kodėl šis tikslas svarbus ir kaip jį pasieksite?" />
    </ModalForm>
  )
}

// ---------------- Habit ----------------
export function HabitFormModal({ habit, onSave, onClose }) {
  const [name, setName] = useState(habit?.name ?? '')
  const [description, setDescription] = useState(habit?.description ?? '')
  const [dailyReward, setDailyReward] = useState(habit?.dailyReward ?? 1)
  // Checkbox: does the habit have a bonus for completing all 7 days of a week?
  const [hasWeekly, setHasWeekly] = useState(habit ? habit.weeklyReward !== null : true)
  const [weeklyReward, setWeeklyReward] = useState(habit?.weeklyReward ?? 5)
  const { busy, error, setError, run } = useSubmit(onSave, onClose)

  const submit = (event) => {
    event.preventDefault()
    const daily = Number(dailyReward)
    const weekly = Number(weeklyReward)
    if (!name.trim()) return setError('Įveskite įpročio pavadinimą.')
    if (dailyReward === '' || daily < 0 || daily > REWARD_MAX) {
      return setError(`Dienos atlygis turi būti nuo 0 iki ${REWARD_MAX}.`)
    }
    if (hasWeekly && (weeklyReward === '' || weekly < 0 || weekly > REWARD_MAX)) {
      return setError(`Savaitės premija turi būti nuo 0 iki ${REWARD_MAX}.`)
    }

    run({
      name: name.trim(),
      description: description.trim() || null,
      dailyReward: daily,
      weeklyReward: hasWeekly ? weekly : null,
    })
  }

  return (
    <ModalForm title={habit ? 'Redaguoti įprotį' : 'Naujas įprotis'} icon={habit ? Pencil : ListChecks}
      onClose={onClose} onSubmit={submit} busy={busy} error={error} submitLabel={habit ? 'Išsaugoti' : 'Sukurti'}>
      <div className="field">
        <label htmlFor="habit-name">Pavadinimas</label>
        <input id="habit-name" className="input" value={name} maxLength={NAME_MAX}
          placeholder="pvz. Skaityti 30 minučių" onChange={(event) => setName(event.target.value)} />
      </div>
      <TextArea id="habit-description" label="Aprašymas" value={description} onChange={setDescription} />

      <div className="form-row">
        <div className="field">
          {/* Number input = spinner with up/down arrows. */}
          <label htmlFor="habit-daily">Dienos atlygis (€)</label>
          <input id="habit-daily" type="number" className="input" min="0" max={REWARD_MAX} step="0.5"
            value={dailyReward} onChange={(event) => setDailyReward(event.target.value)} />
        </div>
        <div className="field">
          <label htmlFor="habit-weekly">Savaitės premija (€)</label>
          <input id="habit-weekly" type="number" className="input" min="0" max={REWARD_MAX} step="0.5"
            value={weeklyReward} disabled={!hasWeekly} onChange={(event) => setWeeklyReward(event.target.value)} />
        </div>
      </div>
      <label className="checkbox">
        <input type="checkbox" checked={hasWeekly} onChange={(event) => setHasWeekly(event.target.checked)} />
        Skirti premiją už visas 7 savaitės dienas
      </label>
    </ModalForm>
  )
}

// ---------------- Completion ----------------
export function CompletionFormModal({ completion, onSave, onClose }) {
  const today = toDateInput()
  const [date, setDate] = useState(completion?.date ?? today)
  const [note, setNote] = useState(completion?.note ?? '')
  const { busy, error, setError, run } = useSubmit(onSave, onClose)

  const submit = (event) => {
    event.preventDefault()
    if (!date) return setError('Pasirinkite datą.')
    if (date > today) return setError('Negalima pažymėti ateities dienos.')
    run({ date, note: note.trim() || null })
  }

  return (
    <ModalForm title={completion ? 'Redaguoti atlikimą' : 'Pažymėti atlikimą'} icon={completion ? Pencil : CalendarCheck}
      onClose={onClose} onSubmit={submit} busy={busy} error={error} submitLabel={completion ? 'Išsaugoti' : 'Pažymėti'}>
      <div className="field">
        {/* Date picker; future dates are disabled in the calendar (max). */}
        <label htmlFor="completion-date">Data</label>
        <input id="completion-date" type="date" className="input" value={date} max={today}
          onChange={(event) => setDate(event.target.value)} />
      </div>
      <TextArea id="completion-note" label="Pastaba" value={note} onChange={setNote}
        placeholder="pvz. Perskaityti 25 puslapiai" />
    </ModalForm>
  )
}
