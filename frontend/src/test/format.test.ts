import { describe, expect, it } from 'vitest'
import { configureFormatting, fmtDate, fmtMoney, hasFlag, humanize, toMask } from '../utils/format'

describe('formatting utilities', () => {
  it('formats dates in the organisation time zone and format', () => {
    configureFormatting({ timeZone: 'Asia/Kolkata', dateFormat: 'dd-MM-yyyy' })
    expect(fmtDate('2026-03-31T20:00:00Z')).toBe('01-04-2026')
    configureFormatting({ dateFormat: 'dd MMM yyyy' })
    expect(fmtDate('2026-12-01T05:00:00Z')).toBe('01 Dec 2026')
    configureFormatting({ dateFormat: 'dd-MM-yyyy' })
  })
  it('formats money in Indian grouping', () => {
    expect(fmtMoney(1234567.5, 'INR')).toContain('12,34,567.5')
  })
  it('parses .NET flag enums into permission masks', () => {
    const mask = toMask('View, Add, Export')
    expect(hasFlag(mask, 'View')).toBe(true)
    expect(hasFlag(mask, 'Add')).toBe(true)
    expect(hasFlag(mask, 'Delete')).toBe(false)
    expect(toMask('All')).toBe(511)
    expect(toMask(3)).toBe(3)
  })
  it('humanizes codes', () => {
    expect(humanize('PartiallyProcessed')).toBe('Partially Processed')
    expect(humanize('stock-transfers')).toBe('Stock transfers')
  })
})
