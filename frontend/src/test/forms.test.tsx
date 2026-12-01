import { describe, expect, it, vi } from 'vitest'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { buildSchema, DynamicForm, type FieldDef } from '../components/forms'

const fields: FieldDef[] = [
  { name: 'name', label: 'Name', required: true },
  { name: 'email', label: 'Email', type: 'email' },
  { name: 'gstin', label: 'GSTIN', pattern: /^[0-9]{2}[A-Za-z0-9]{13}$/, patternMessage: 'GSTIN must be 15 characters' },
  { name: 'qty', label: 'Quantity', type: 'number', min: 0 },
]

describe('form validation (zod schema from field definitions)', () => {
  it('validates required, email, pattern and numeric ranges', () => {
    const schema = buildSchema(fields)
    expect(schema.safeParse({ name: '', email: '', gstin: '', qty: '' }).success).toBe(false)
    expect(schema.safeParse({ name: 'A', email: 'bad', gstin: '', qty: '' }).success).toBe(false)
    expect(schema.safeParse({ name: 'A', email: '', gstin: '123', qty: '' }).success).toBe(false)
    expect(schema.safeParse({ name: 'A', email: '', gstin: '', qty: -1 }).success).toBe(false)
    expect(schema.safeParse({ name: 'A', email: 'a@b.co', gstin: '27ABCDE1234F1Z5', qty: '5' }).success).toBe(true)
  })

  it('blocks submission and shows messages for invalid input', async () => {
    const onSubmit = vi.fn()
    render(<DynamicForm fields={fields} onSubmit={onSubmit} />)
    fireEvent.click(screen.getByRole('button', { name: 'Save' }))
    expect(await screen.findByText('Name is required')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits cleaned values', async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined)
    render(<DynamicForm fields={fields} onSubmit={onSubmit} />)
    fireEvent.change(screen.getByLabelText(/^Name/), { target: { value: 'Widget' } })
    fireEvent.change(screen.getByLabelText('Quantity'), { target: { value: '7' } })
    fireEvent.click(screen.getByRole('button', { name: 'Save' }))
    await waitFor(() => expect(onSubmit).toHaveBeenCalled())
    expect(onSubmit.mock.calls[0][0]).toMatchObject({ name: 'Widget', qty: 7, email: null })
  })
})
