export const splitStoredFilePaths = (value?: string | null): string[] =>
  (value ?? '')
    .split('|')
    .map((path) => path.trim())
    .filter(Boolean)

export const storedFileName = (path: string): string => {
  const fileName = path.split('/').filter(Boolean).at(-1) ?? path
  return fileName.replace(/^[0-9a-f]{32}_/i, '')
}
