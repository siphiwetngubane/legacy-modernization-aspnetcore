/** Prices come back as decimals from SQL Server; the catalogue is priced in NOK. */
export function money(amount: number): string {
  return new Intl.NumberFormat('nb-NO', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(amount);
}

export function dateTime(iso: string): string {
  const value = iso.endsWith('Z') ? iso : `${iso}Z`;
  return new Date(value).toLocaleString('en-GB', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function timeOnly(iso: string): string {
  const value = iso.endsWith('Z') ? iso : `${iso}Z`;
  return new Date(value).toLocaleTimeString('en-GB', {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  });
}

export function shortId(id: string): string {
  return id.slice(0, 8).toUpperCase();
}
