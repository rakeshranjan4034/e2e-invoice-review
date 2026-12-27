import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { UploadStep } from './UploadStep'

afterEach(cleanup)

describe('UploadStep', () => {
  function drop(file: File) {
    const onChoose = vi.fn()
    const onProcess = vi.fn()
    render(<UploadStep file={null} error={null} onChoose={onChoose} onProcess={onProcess} onBack={vi.fn()} />)
    fireEvent.drop(screen.getByRole('button', { name: /drop an invoice/i }), {
      dataTransfer: { files: [file] },
    })
    return { onChoose, onProcess }
  }

  it('accepts a PDF at the 4 MiB limit without starting processing', () => {
    const file = new File([new Uint8Array(4 * 1024 * 1024)], 'invoice.pdf', { type: 'application/pdf' })
    const { onChoose, onProcess } = drop(file)
    expect(onChoose).toHaveBeenCalledWith(file)
    expect(onProcess).not.toHaveBeenCalled()
  })

  it.each([
    ['text/plain', 10, 'Choose a PDF, JPEG, or PNG document.'],
    ['image/png', 4 * 1024 * 1024 + 1, 'This demo accepts files up to 4 MB.'],
  ])('rejects invalid %s files before preview', (type, bytes, message) => {
    const { onChoose } = drop(new File([new Uint8Array(bytes)], 'sample', { type }))
    expect(screen.getByRole('alert').textContent).toBe(message)
    expect(onChoose).not.toHaveBeenCalled()
  })
})
