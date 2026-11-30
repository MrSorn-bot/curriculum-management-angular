import { DegreeLevel } from '../../core/models';

export type DegreeType = 'SCIENCE' | 'EDUCATION' | 'CUSTOM';

export interface DegreeNames {
  degreeNameTh: string;
  degreeNameEn: string;
  degreeAbbrTh: string;
  degreeAbbrEn: string;
}

const PRESETS: Record<DegreeLevel, Record<'SCIENCE' | 'EDUCATION', DegreeNames>> = {
  BACHELOR: {
    SCIENCE: {
      degreeNameTh: 'วิทยาศาสตรบัณฑิต',
      degreeNameEn: 'Bachelor of Science',
      degreeAbbrTh: 'วท.บ.',
      degreeAbbrEn: 'B.Sc.',
    },
    EDUCATION: {
      degreeNameTh: 'ครุศาสตรบัณฑิต',
      degreeNameEn: 'Bachelor of Education',
      degreeAbbrTh: 'ค.บ.',
      degreeAbbrEn: 'B.Ed.',
    },
  },
  MASTER: {
    SCIENCE: {
      degreeNameTh: 'วิทยาศาสตรมหาบัณฑิต',
      degreeNameEn: 'Master of Science',
      degreeAbbrTh: 'วท.ม.',
      degreeAbbrEn: 'M.Sc.',
    },
    EDUCATION: {
      degreeNameTh: 'ครุศาสตรมหาบัณฑิต',
      degreeNameEn: 'Master of Education',
      degreeAbbrTh: 'ค.ม.',
      degreeAbbrEn: 'M.Ed.',
    },
  },
  DOCTORATE: {
    SCIENCE: {
      degreeNameTh: 'ปรัชญาดุษฎีบัณฑิต',
      degreeNameEn: 'Doctor of Philosophy',
      degreeAbbrTh: 'ปร.ด.',
      degreeAbbrEn: 'Ph.D.',
    },
    EDUCATION: {
      degreeNameTh: 'ครุศาสตรดุษฎีบัณฑิต',
      degreeNameEn: 'Doctor of Education',
      degreeAbbrTh: 'ค.ด.',
      degreeAbbrEn: 'Ed.D.',
    },
  },
};

export function degreePreset(level: DegreeLevel, type: 'SCIENCE' | 'EDUCATION'): DegreeNames {
  return PRESETS[level][type];
}

/** Recognises whether stored degree names match a preset, so editing keeps the right mode. */
export function detectDegreeType(level: DegreeLevel, names: Partial<DegreeNames>): DegreeType {
  for (const type of ['SCIENCE', 'EDUCATION'] as const) {
    const preset = PRESETS[level][type];
    if (
      names.degreeNameTh === preset.degreeNameTh &&
      names.degreeNameEn === preset.degreeNameEn &&
      names.degreeAbbrTh === preset.degreeAbbrTh &&
      names.degreeAbbrEn === preset.degreeAbbrEn
    ) {
      return type;
    }
  }
  return 'CUSTOM';
}

/** Thai Buddhist-era year (e.g. 2026 → 2569) used for curriculum years. */
export const CURRENT_THAI_YEAR = new Date().getFullYear() + 543;
