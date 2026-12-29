import { STEP_TITLES } from './steps'

/** Numbered circles on wide screens, "Step N of 8" text on narrow screens (CSS decides). */
export default function Stepper({ step }: { step: number }) {
  return (
    <nav aria-label="Progress" className="stepper">
      <p className="step-count">
        Step {step + 1} of {STEP_TITLES.length}
      </p>
      <ol className="step-list">
        {STEP_TITLES.map((title, index) => (
          <li
            key={title}
            aria-current={index === step ? 'step' : undefined}
            className={index < step ? 'done' : index === step ? 'current' : undefined}
          >
            <span className="step-circle" aria-hidden="true">
              {index + 1}
            </span>
            <span className="step-title">{title}</span>
          </li>
        ))}
      </ol>
    </nav>
  )
}
