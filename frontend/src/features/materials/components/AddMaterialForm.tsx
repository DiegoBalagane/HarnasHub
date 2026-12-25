import { useState } from 'react'
import type { MaterialCategory } from '../../../services/materialsApi'
import { materialCategories, materialCategoryLabels } from '../labels'
import { useAddMaterial } from '../hooks/useMaterials'

interface AddMaterialFormProps {
  /** Called after saving, e.g. to close the modal hosting the form. */
  onDone?: () => void
}

/** Coach/Manager-only form for adding a training material link. */
export function AddMaterialForm({ onDone }: AddMaterialFormProps) {
  const [title, setTitle] = useState('')
  const [url, setUrl] = useState('')
  const [category, setCategory] = useState<MaterialCategory | ''>('')
  const [description, setDescription] = useState('')
  const addMaterial = useAddMaterial()

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    addMaterial.mutate(
      { title, url, category: category || undefined, description: description || undefined },
      {
        onSuccess: () => {
          setTitle('')
          setUrl('')
          setCategory('')
          setDescription('')
          onDone?.()
        },
      },
    )
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="flex w-full max-w-xl flex-col gap-3 rounded-md border border-surface-border p-4"
    >
      <h2 className="font-medium">Dodaj materiał</h2>

      <div className="flex gap-3">
        <input
          required
          placeholder="Tytuł"
          value={title}
          onChange={(event) => setTitle(event.target.value)}
          className="flex-1 rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
        />
        <select
          value={category}
          onChange={(event) => setCategory(event.target.value as MaterialCategory | '')}
          className="w-48 rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
        >
          <option value="">Kategoria (opcjonalnie)</option>
          {materialCategories.map((value) => (
            <option key={value} value={value}>
              {materialCategoryLabels[value]}
            </option>
          ))}
        </select>
      </div>

      <input
        required
        placeholder="Link"
        value={url}
        onChange={(event) => setUrl(event.target.value)}
        className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
      />

      <textarea
        placeholder="Opis (opcjonalnie)"
        value={description}
        onChange={(event) => setDescription(event.target.value)}
        className="rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
      />

      {addMaterial.isError && <p className="text-sm text-danger-400">Nie udało się dodać materiału.</p>}

      <button
        type="submit"
        disabled={addMaterial.isPending}
        className="self-start rounded-md bg-primary-500 px-4 py-2 text-sm font-medium text-primary-950 transition hover:bg-primary-400 disabled:opacity-50"
      >
        {addMaterial.isPending ? 'Dodawanie…' : 'Dodaj materiał'}
      </button>
    </form>
  )
}
