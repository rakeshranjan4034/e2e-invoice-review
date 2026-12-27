import { expect, it } from 'vitest'
import { summarizeReview } from './review-outcome'
import type { ValidationIssue } from './types'

const warning: ValidationIssue = {
  severity: 'warning', code: 'purchase_order_missing', field: 'purchase_order', message: 'Missing PO',
}

it('distinguishes nonblocking warnings from approval errors', () => {
  expect(summarizeReview('ready', [warning])).toMatchObject({
    kind: 'attention', errorCount: 0, warningCount: 1,
  })
  expect(summarizeReview('needs_review', [warning, {
    severity: 'error', code: 'duplicate_invoice', field: 'invoice_number', message: 'Duplicate',
  }])).toMatchObject({ kind: 'attention', errorCount: 1, warningCount: 1 })
})

it('never reports a failed extraction as a clean review', () => {
  expect(summarizeReview('failed', []).kind).toBe('failed')
  expect(summarizeReview('ready', []).kind).toBe('passed')
})
