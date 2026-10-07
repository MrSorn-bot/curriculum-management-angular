export interface CopyCandidate {
  componentGroupId: number
  componentTypeId: number
  componentTypeNameTh: string
  groupTypeId: number
  groupTypeNameTh: string
  isCore: boolean
  isCopyAllowed: boolean
  effectiveCopyAllowed: boolean
  courseCount: number
  minCredits: number
}

export interface StructureCopySource {
  majorId: number
  majorNameTh: string
  groupCount: number
  courseCount: number
  groups: CopyCandidate[]
}

export interface StructureCopyPreview {
  targetMajorId: number
  targetMajorNameTh: string
  curriculumId: number
  sources: StructureCopySource[]
}

export interface CopyStructureResult { createdGroupCount: number; createdCourseRelationCount: number }
