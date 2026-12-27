import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { CorrectionEmailDialog } from './CorrectionEmailDialog'

// jsdom does not implement the native modal API. Only visibility matters here.
HTMLDialogElement.prototype.showModal = function () { this.open = true }

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})

function show(writeText: (text: string) => Promise<void>) {
  vi.stubGlobal('navigator', { clipboard: { writeText } })
  const onClose = vi.fn()
  const draft = { recipient_name: 'Sample Supplier', subject: 'Missing VAT', body: 'Please correct the VAT ID.' }
  render(<CorrectionEmailDialog open draft={draft} loading={false} error={null} onClose={onClose} />)
  fireEvent.click(screen.getByRole('button', { name: 'Copy email' }))
  return onClose
}

it('copies the subject and body and leaves closing to the reviewer', async () => {
  const writeText = vi.fn().mockResolvedValue(undefined)
  const onClose = show(writeText)
  await screen.findByText('Copied')
  expect(writeText).toHaveBeenCalledWith('Subject: Missing VAT\n\nPlease correct the VAT ID.')
  expect(onClose).not.toHaveBeenCalled()
  fireEvent.click(screen.getByText('Close'))
  expect(onClose).toHaveBeenCalledOnce()
})

it('keeps the draft visible when clipboard access fails', async () => {
  show(vi.fn().mockRejectedValue(new Error('Denied')))
  expect((await screen.findByRole('alert')).textContent).toContain('copy it manually')
  expect(screen.getByDisplayValue('Please correct the VAT ID.')).toBeTruthy()
})
