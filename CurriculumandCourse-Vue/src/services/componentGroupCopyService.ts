import api from './api'
import type { CopyStructureResult, StructureCopyPreview } from '@/models/component-group-copy'

export const componentGroupCopyService = {
  getPreview(targetMajorId: number) {
    return api.get<StructureCopyPreview>('/ComponentGroups/copy-preview', { params: { targetMajorId } })
  },
  copy(sourceMajorId: number, targetMajorId: number, groupTypeId: number, componentTypeId?: number | null) {
    return api.post<CopyStructureResult>('/ComponentGroups/copy-structure', {
      sourceMajorId,
      targetMajorId,
      groupTypeId,
      componentTypeId: componentTypeId ?? null,
    })
  },
}
