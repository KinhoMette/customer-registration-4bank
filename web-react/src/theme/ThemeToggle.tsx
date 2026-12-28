import { useState } from 'react'
import { applyTheme, readTheme, saveTheme, type ThemeChoice } from './theme'

const CHOICES: { value: ThemeChoice; label: string }[] = [
  { value: 'light', label: 'Light' },
  { value: 'dark', label: 'Dark' },
  { value: 'system', label: 'System' },
]

export default function ThemeToggle() {
  const [choice, setChoice] = useState<ThemeChoice>(readTheme)

  function select(next: ThemeChoice) {
    setChoice(next)
    applyTheme(next)
    saveTheme(next)
  }

  return (
    <fieldset className="theme-toggle">
      <legend>Theme</legend>
      <div className="options">
        {CHOICES.map((c) => (
          <button key={c.value} type="button" aria-pressed={choice === c.value} onClick={() => select(c.value)}>
            {c.label}
          </button>
        ))}
      </div>
    </fieldset>
  )
}
