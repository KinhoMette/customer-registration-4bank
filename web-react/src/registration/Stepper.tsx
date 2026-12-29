import { STEP_TITLES } from './steps'

interface StepperProps {
  step: number
  /** Steps with a field that failed a check. A small marker only: it never blocks anything. */
  stepsWithErrors?: ReadonlySet<number>
}

/** Numbered circles on wide screens, "Step N of 8" text on narrow screens (CSS decides). */
export default function Stepper({ step, stepsWithErrors }: StepperProps) {
  return (
    <nav aria-label="Progress" className="stepper">
      <p className="step-count">
        Step {step + 1} of {STEP_TITLES.length}
        {stepsWithErrors && stepsWithErrors.size > 0 ? (
          <span className="step-flag"> (some steps have fields to fix)</span>
        ) : null}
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
            {stepsWithErrors?.has(index) ? (
              <span className="step-flag">
                <span aria-hidden="true">!</span>
                <span className="visually-hidden"> (has fields to fix)</span>
              </span>
            ) : null}
          </li>
        ))}
      </ol>
    </nav>
  )
}
