// Compare a running, empty local instance with the fictional corpus. No third-party packages.
import { readFile } from 'node:fs/promises'

const [mode, port = '8000'] = process.argv.slice(2)
if (!['samples', 'azure'].includes(mode) || !/^\d+$/.test(port)) {
  throw Error('Usage: node scripts/evaluate-corpus.mjs samples|azure [port]')
}
const api = 'http://localhost:' + port + '/api'
async function call(path, init) {
  const response = await fetch(api + path, init)
  if (!response.ok) throw Error(await response.text())
  if (response.status !== 204) return response.json()
}
if ((await call('/mode')).mode !== mode) throw Error('Server mode does not match the requested evaluator.')
if ((await call('/documents')).length) throw Error('Use an empty DATA_DIRECTORY to avoid duplicate interference.')
const samples = new URL('../samples/', import.meta.url)
const corpus = JSON.parse(await readFile(new URL('manifest.json', samples)))
const ids = []
let passed = 0
try {
  for (const { filename, expected, expected_issue_codes: codes } of corpus) {
    try {
      const body = new FormData()
      const bytes = await readFile(new URL('generated/' + filename, samples))
      body.append('file', new Blob([bytes]), filename)
      const doc = await call('/documents', { method: 'POST', body })
      ids.push(doc.id)
      const different = Object.keys(expected).filter(key => {
        const actual = doc.review_data[key]
        if (actual === expected[key]) return false
        return !(['invoice_total', 'subtotal', 'total_tax'].includes(key) && actual != null &&
          expected[key] != null && Number(actual) === Number(expected[key]))
      })
      const issues = doc.issues.map(i => i.code).sort()
      if (different.length || JSON.stringify(issues) !== JSON.stringify(codes.sort())) {
        console.log(filename, { different, issues, expectedCodes: codes })
      } else {
        passed++
      }
    } catch (error) {
      console.error(filename, error.message)
    }
  }
} finally {
  for (const id of ids) await call('/documents/' + id, { method: 'DELETE' })
}
console.log(mode, passed + '/' + corpus.length, 'matched fields and policy codes')
if (passed !== corpus.length) process.exitCode = 1
