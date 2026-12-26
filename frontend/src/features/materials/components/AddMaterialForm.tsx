import { Input, Select, Textarea } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState } from 'react'
import type { MaterialCategory } from '../../../services/materialsApi'
import { materialCategories, materialCategoryLabels } from '../labels'
import { useAddMaterial } from '../hooks/useMaterials'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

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
  useUnsavedWork(title !== '' || url !== '' || category !== '' || description !== '')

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
    <form onSubmit={handleSubmit} className="flex w-full flex-col gap-3">
      <div className="grid gap-3 sm:grid-cols-[1fr_14rem]">
        <Input
          aria-label="Tytuł"
          required
          placeholder="Tytuł"
          value={title}
          onChange={(event) => setTitle(event.target.value)}
        />
        <Select
          aria-label="Kategoria"
          value={category}
          onChange={(event) => setCategory(event.target.value as MaterialCategory | '')}
        >
          <option value="">Kategoria (opcjonalnie)</option>
          {materialCategories.map((value) => (
            <option key={value} value={value}>
              {materialCategoryLabels[value]}
            </option>
          ))}
        </Select>
      </div>

      <Input
        aria-label="Link"
        required
        placeholder="Link"
        value={url}
        onChange={(event) => setUrl(event.target.value)}
      />

      <Textarea
        aria-label="Opis (opcjonalnie)"
        placeholder="Opis (opcjonalnie)"
        value={description}
        onChange={(event) => setDescription(event.target.value)}
      />

      {addMaterial.isError && <p className="text-sm text-danger-400">Nie udało się dodać materiału.</p>}

      <Button type="submit" disabled={addMaterial.isPending}>
        {addMaterial.isPending ? 'Dodawanie…' : 'Dodaj materiał'}
      </Button>
    </form>
  )
}
