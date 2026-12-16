import type { Meta, Position, PreferredFoot } from './types'

const eur = new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'EUR', maximumFractionDigits: 0 })
const dateFmt = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'long', year: 'numeric' })
const dateTimeFmt = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium', timeStyle: 'short' })

export const formatEur = (v: number | null | undefined) => (v == null ? '—' : eur.format(v))

export function formatNumber(v: number | null | undefined, decimals = 0): string {
  if (v == null) return '—'
  return v.toLocaleString('pl-PL', { minimumFractionDigits: decimals, maximumFractionDigits: decimals })
}

export const formatDate = (iso: string | null | undefined) => (iso ? dateFmt.format(new Date(iso)) : '—')
export const formatDateTime = (iso: string) => dateTimeFmt.format(new Date(iso))

export function positionLabel(meta: Meta | null, pos: Position, short = false): string {
  const p = meta?.positions.find((x) => x.value === pos)
  if (!p) return pos
  return short ? p.short : p.label
}

/**skrót szczegółowej pozycji (np. LO), a gdy jej nie ma skrót grupy (np. BO)*/
export function positionShort(meta: Meta | null, pos: Position, detailed: string | null): string {
  const d = detailed ? meta?.detailedPositions.find((x) => x.label === detailed) : undefined
  return d ? d.short : positionLabel(meta, pos, true)
}

export function footLabel(meta: Meta | null, foot: PreferredFoot | null): string {
  if (!foot) return '—'
  return meta?.feet.find((f) => f.value === foot)?.label ?? foot
}

/**Kolor paska percentyla: niski / średni / wysoki*/
export function percentileClass(p: number | null): string {
  if (p == null) return 'pct-none'
  if (p >= 66) return 'pct-high'
  if (p >= 33) return 'pct-mid'
  return 'pct-low'
}
