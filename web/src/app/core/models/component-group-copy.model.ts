export interface CopyCandidate {
  componentGroupId: number;
  componentTypeId: number;
  componentTypeNameTh: string;
  groupTypeId: number;
  groupTypeNameTh: string;
  isCore: boolean;
  isCopyAllowed: boolean;
  effectiveCopyAllowed: boolean;
  courseCount: number;
  minCredits: number;
  alreadyExistsInTarget?: boolean;
  targetCourseCount?: number;
  newCourseCount?: number;
  duplicateCourseCount?: number;
  courses: CopyCourse[];
}

export interface CopyCourse {
  courseId: number;
  courseCode?: string | null;
  courseNameTh: string;
  credit: number;
  /** กลุ่มในวิชาเอกปลายทางที่มีรายวิชานี้อยู่แล้ว (null = ยังไม่มีในวิชาเอก) */
  existingGroupTypeNameTh?: string | null;
}

export interface StructureCopySource {
  majorId: number;
  majorNameTh: string;
  groupCount: number;
  courseCount: number;
  groups: CopyCandidate[];
}

export interface StructureCopyPreview {
  targetMajorId: number;
  targetMajorNameTh: string;
  curriculumId: number;
  sources: StructureCopySource[];
}

export interface CopyStructureResult {
  createdGroupCount: number;
  createdCourseRelationCount: number;
  skippedDuplicateCourseCount?: number;
  message?: string;
}
