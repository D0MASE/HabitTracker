import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  CalendarCheck, Check, ChevronLeft, ChevronRight, Coins, Flame, LayoutDashboard, Target, Trophy,
} from 'lucide-react'
import { completionsApi, dashboardApi } from '../api/endpoints'
import { useAuth } from '../auth/AuthContext'
import PageHeader from '../components/PageHeader'
import Skeleton from '../components/Skeleton'
import EmptyState from '../components/EmptyState'
import { useToast } from '../components/Toast'
import { addDays, formatDate, formatMoney, toDateInput } from '../utils/format'

const DAY_LABELS = ['Pr', 'An', 'Tr', 'Kt', 'Pn', 'Š', 'S']

/**
 * Weekly summary. One API call (GET /api/dashboard) returns data built from
 * goals + habits + completions: statistics, streaks and earned rewards.
 */
export default function DashboardPage() {
  const { user } = useAuth()
  const toast = useToast()
  const today = toDateInput()
  // Any day of the shown week; the server returns that week's Monday..Sunday.
  const [date, setDate] = useState(today)
  const [data, setData] = useState(null)

  const load = useCallback(async () => {
    try {
      setData(await dashboardApi.get(date))
    } catch (err) {
      toast.error(err.message)
    }
  }, [date, toast])

  useEffect(() => {
    load()
  }, [load])

  const completeToday = async (habit) => {
    try {
      await completionsApi.create(habit.goalId, habit.habitId, { date: today, note: null })
      toast.success(`„${habit.habitName}“ atliktas! Serija auga.`)
      load()
    } catch (err) {
      toast.error(err.status === 409 ? 'Šiandien jau pažymėta.' : err.message)
    }
  }

  const isCurrentWeek = data && today >= data.weekStart && today <= data.weekEnd

  return (
    <>
      <PageHeader
        icon={LayoutDashboard}
        title={`Labas, ${user?.nickName ?? ''}!`}
        subtitle={data ? `Savaitė: ${formatDate(data.weekStart, { month: 'long', day: 'numeric' })} – ${formatDate(data.weekEnd)}` : ' '}
        actions={
          <>
            <button type="button" className="btn btn--ghost" aria-label="Ankstesnė savaitė"
              onClick={() => setDate(addDays(data?.weekStart ?? date, -7))}>
              <ChevronLeft size={18} />
            </button>
            <label htmlFor="week-date" className="sr-only">Pasirinkti savaitę</label>
            <input id="week-date" type="date" className="input" style={{ width: 'auto' }} value={date}
              onChange={(event) => event.target.value && setDate(event.target.value)} />
            <button type="button" className="btn btn--ghost" aria-label="Kita savaitė"
              onClick={() => setDate(addDays(data?.weekStart ?? date, 7))}>
              <ChevronRight size={18} />
            </button>
            {!isCurrentWeek && (
              <button type="button" className="btn" onClick={() => setDate(today)}>Ši savaitė</button>
            )}
          </>
        }
      />

      {!data ? (
        <>
          <div className="stats-grid">
            {[1, 2, 3, 4].map((key) => <div key={key} className="skeleton" style={{ height: 96 }} />)}
          </div>
          <Skeleton count={3} height={200} />
        </>
      ) : (
        <>
          <section className="stats-grid" aria-label="Savaitės statistika">
            <div className="card stat">
              <span className="stat__icon"><Target size={24} /></span>
              <div>
                <div className="stat__value">{data.goalCount} / {data.habitCount}</div>
                <div className="stat__label">Tikslai / įpročiai</div>
              </div>
            </div>
            <div className="card">
              <div className="stat">
                <span className="stat__icon stat__icon--success"><CalendarCheck size={24} /></span>
                <div>
                  <div className="stat__value">{data.completionRate}%</div>
                  <div className="stat__label">{data.completionsThisWeek} iš {data.possibleCompletionsThisWeek} atlikta</div>
                </div>
              </div>
              <div className="progress" style={{ marginTop: 12 }}>
                <div className="progress__bar" key={data.weekStart} style={{ width: `${data.completionRate}%` }} />
              </div>
            </div>
            <div className="card stat">
              <span className="stat__icon stat__icon--accent"><Coins size={24} /></span>
              <div>
                <div className="stat__value">{formatMoney(data.rewardEarned)}</div>
                <div className="stat__label">Uždirbta per savaitę</div>
              </div>
            </div>
            <div className="card stat">
              <span className="stat__icon stat__icon--accent"><Flame size={24} /></span>
              <div>
                <div className="stat__value">{data.bestCurrentStreak} d.</div>
                <div className="stat__label">Ilgiausia dabartinė serija</div>
              </div>
            </div>
          </section>

          {data.habits.length === 0 ? (
            <EmptyState
              title="Dar nėra įpročių"
              text="Sukurkite tikslą ir pridėkite jam įpročių - čia matysite savaitės progresą."
              action={<Link to="/goals" className="btn"><Target size={18} /> Į tikslus</Link>}
            />
          ) : (
            <div className="card-grid">
              {data.habits.map((habit) => {
                const doneToday = habit.completedDates.includes(today)
                return (
                  <article key={habit.habitId} className="card card--interactive item-card">
                    <div className="item-card__title">
                      <div>
                        <h3><Link to={`/goals/${habit.goalId}/habits/${habit.habitId}`}>{habit.habitName}</Link></h3>
                        <small className="muted">{habit.goalName}</small>
                      </div>
                      <span className="badge badge--accent" title="Dabartinė serija">
                        <Flame size={14} /> {habit.currentStreak}
                      </span>
                    </div>

                    <div className="week-days" aria-label="Savaitės dienos">
                      {DAY_LABELS.map((label, index) => {
                        const day = addDays(data.weekStart, index)
                        const done = habit.completedDates.includes(day)
                        const classes = ['week-day', done && 'week-day--done', day === today && 'week-day--today']
                        return (
                          <div key={day} className={classes.filter(Boolean).join(' ')} title={formatDate(day)}>
                            <span className="week-day__dot">{done && <Check size={16} strokeWidth={3} />}</span>
                            {label}
                          </div>
                        )
                      })}
                    </div>

                    <div className="item-card__meta">
                      <span className="badge"><Trophy size={14} /> Rekordas {habit.longestStreak} d.</span>
                      <span className="badge badge--success"><Coins size={14} /> {formatMoney(habit.totalRewardEarned)}</span>
                      {habit.weeklyBonusEarned > 0 && <span className="badge badge--accent">+ savaitės premija</span>}
                    </div>

                    {isCurrentWeek && (
                      <button type="button" className={`btn btn--small ${doneToday ? 'btn--ghost' : 'btn--success'}`}
                        disabled={doneToday} onClick={() => completeToday(habit)}>
                        <CalendarCheck size={16} /> {doneToday ? 'Šiandien atlikta' : 'Atlikta šiandien'}
                      </button>
                    )}
                  </article>
                )
              })}
            </div>
          )}
        </>
      )}
    </>
  )
}
