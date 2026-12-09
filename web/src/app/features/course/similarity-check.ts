import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  resource,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

import { Course, Curriculum, Major, SimilarityCheckResult } from '../../core/models';
import { CourseApi, SimilarityCheckApi } from '../../core/services/course.service';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { MajorApi } from '../../core/services/major.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { debouncedSignal } from '../../core/utils/signals';
import { focusOnViewChange } from '../../shared/ui/focus-on-view-change';

type EntityType = 'course' | 'curriculum' | 'major';

interface PickerOption {
  id: number;
  label: string;
  sub: string;
  check: () => Promise<SimilarityCheckResult[]>;
}

const SEARCH_LABELS: Record<EntityType, string> = {
  course: 'ค้นหารหัส / ชื่อรายวิชา / ปีรายวิชา',
  curriculum: 'ค้นหารหัส / ชื่อหลักสูตร / ปีหลักสูตร',
  major: 'ค้นหาชื่อสาขา / หลักสูตร / ปีหลักสูตร',
};

// พิมพ์ไม่ครบได้ และพิมพ์หลายคำคั่นด้วยช่องว่างได้ (ทุกคำต้องตรง)
const SEARCH_PLACEHOLDERS: Record<EntityType, string> = {
  course: 'พิมพ์บางส่วนได้ เช่น CS ปัญญา 2569',
  curriculum: 'พิมพ์บางส่วนได้ เช่น สถิติ 2569',
  major: 'พิมพ์บางส่วนได้ เช่น คอมพิวเตอร์ 2569',
};

@Component({
  selector: 'app-similarity-check',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule],
  templateUrl: './similarity-check.html',
})
export class SimilarityCheck {
  private readonly courseApi = inject(CourseApi);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly majorApi = inject(MajorApi);
  private readonly checkApi = inject(SimilarityCheckApi);

  protected readonly entityType = signal<EntityType>('course');
  protected readonly keyword = signal('');
  private readonly term = debouncedSignal(this.keyword);
  protected readonly selected = signal<PickerOption | null>(null);
  protected readonly results = signal<SimilarityCheckResult[] | null>(null);
  protected readonly checking = signal(false);
  protected readonly checkError = signal('');

  protected readonly searchLabel = computed(() => SEARCH_LABELS[this.entityType()]);
  protected readonly searchPlaceholder = computed(() => SEARCH_PLACEHOLDERS[this.entityType()]);
  protected readonly yearLabel = computed(() =>
    this.entityType() === 'course' ? 'ปีรายวิชา' : 'พ.ศ.',
  );

  protected readonly options = resource({
    params: () =>
      this.selected() ? undefined : { type: this.entityType(), search: this.term().trim() || null },
    loader: async ({ params }): Promise<PickerOption[]> => {
      const query = { search: params.search, pageIndex: 1, pageSize: 20 };
      if (params.type === 'course')
        return (await this.courseApi.getAll(query)).data.map((c) => this.courseOption(c));
      if (params.type === 'curriculum') {
        return (await this.curriculumApi.getAll(query)).data.map((c) => this.curriculumOption(c));
      }
      return (await this.majorApi.getAll(query)).data.map((m) => this.majorOption(m));
    },
  });

  protected readonly optionsError = computed(() =>
    this.options.error() ? getApiErrorMessage(this.options.error(), 'ค้นหาข้อมูลไม่สำเร็จ') : '',
  );

  constructor() {
    focusOnViewChange(() => (this.selected() ? 'sim-change' : 'sim-search'));
  }

  protected changeType(type: EntityType): void {
    this.entityType.set(type);
    this.clearSelection();
  }

  protected clearSelection(): void {
    this.selected.set(null);
    this.keyword.set('');
    this.results.set(null);
    this.checkError.set('');
  }

  protected async select(option: PickerOption): Promise<void> {
    this.selected.set(option);
    this.keyword.set(option.label);
    this.results.set(null);
    this.checkError.set('');
    this.checking.set(true);
    try {
      this.results.set(await option.check());
    } catch (error) {
      this.checkError.set(getApiErrorMessage(error, 'ตรวจสอบข้อมูลไม่สำเร็จ'));
    } finally {
      this.checking.set(false);
    }
  }

  private courseOption(course: Course): PickerOption {
    const code = course.courseCode?.trim() || `#${course.courseId}`;
    const year = course.courseYear ? ` (ปี ${course.courseYear})` : '';
    return {
      id: course.courseId,
      label: `${code} - ${course.courseNameTh}${year}`,
      sub: course.courseNameEn ?? '',
      check: () =>
        this.checkApi.checkCourses({
          entityId: course.courseId,
          code: course.courseCode,
          nameTh: course.courseNameTh,
          nameEn: course.courseNameEn,
          descriptionTh: course.descriptionTh,
          descriptionEn: course.descriptionEn,
          courseYear: course.courseYear,
        }),
    };
  }

  private curriculumOption(c: Curriculum): PickerOption {
    return {
      id: c.curriculumId,
      label: `${c.curriculumCode} - ${c.curriculumNameTh} (พ.ศ. ${c.curriculumYear})`,
      sub: c.curriculumNameEn ?? '',
      check: () =>
        this.checkApi.checkCurriculums({
          entityId: c.curriculumId,
          code: c.curriculumCode,
          nameTh: c.curriculumNameTh,
          nameEn: c.curriculumNameEn,
          curriculumYear: c.curriculumYear,
        }),
    };
  }

  private majorOption(m: Major): PickerOption {
    const year = m.curriculumYear ? ` (พ.ศ. ${m.curriculumYear})` : '';
    return {
      id: m.majorId,
      label: m.majorNameTh,
      sub: `หลักสูตร ${m.curriculumCode} - ${m.curriculumNameTh}${year}`,
      check: () =>
        this.checkApi.checkMajors({
          entityId: m.majorId,
          curriculumId: m.curriculumId,
          nameTh: m.majorNameTh,
          nameEn: m.majorNameEn,
          description: m.description,
          curriculumYear: m.curriculumYear ?? null,
        }),
    };
  }
}
