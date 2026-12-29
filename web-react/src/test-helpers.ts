import { screen } from '@testing-library/react'
import type userEvent from '@testing-library/user-event'

type User = ReturnType<typeof userEvent.setup>

/** Clicks "Next" (or "Review" on the last form step) the given number of times. */
export async function next(user: User, times = 1) {
  for (let i = 0; i < times; i++) {
    await user.click(screen.getByRole('button', { name: /^(Next|Review)$/ }))
  }
}

/** Moves from the first step to the step with the given zero-based index. */
export async function goToStep(user: User, index: number) {
  await next(user, index)
}

/** Clicks Next until the review step (the one with "Submit application") is shown. */
export async function toReview(user: User) {
  while (!screen.queryByRole('button', { name: /^Submit/ })) {
    await next(user)
  }
}
