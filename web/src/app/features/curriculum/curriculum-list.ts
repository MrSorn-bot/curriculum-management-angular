import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  resource,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { Curriculum, DegreeLevel, Major } from '../../core/models';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { MajorApi } from '../../core/services/major.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { fetchAllPages } from '../../core/utils/files';
import {
  DEGREE_LEVELS,
  degreeLevelLabel,
  formatThaiDate,
  fullDegreeNames,
} from '../../core/utils/labels';
import { debouncedSignal } from '../../core/utils/signals';
import { Icon } from '../../shared/ui/icon';
import { PdfActions } from '../../shared/ui/pdf-actions';
import { StatusBadge } from '../../shared/ui/status-badge';
import { MajorDocumentsDialog } from '../major/major-documents-dialog';
import { MajorRemoval } from '../major/major-removal.service';
import { CurriculumFormDialog } from './curriculum-form-dialog';

/** The API's largest page, so one request normally brings every major for the whole list. */
const MAJORS_PAGE_SIZE = 1000;

/**
 * A curriculum and its table rows: one per major, or a single `null` row when it has none.
 * Each group is its own `<tbody>`, so the curriculum's header cell covers exactly its rows.
 */
interface CurriculumGroup {
  curriculum: Curriculum;
  rows: MajorRow[];
}

interface MajorRow {
  major: Major | null;
  degree: ReturnType<typeof fullDegreeNames>;
}

@Component({
  selector: 'app-curriculum-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    RouterLink,
    Icon,
    PdfActions,
    StatusBadge,
    CurriculumFormDialog,
    MajorDocumentsDialog,
  ],
  templateUrl: './curriculum-list.html',
})
export class CurriculumList {
  private readonly api = inject(CurriculumApi);
  private readonly majorApi = inject(MajorApi);
  private readonly majorRemoval = inject(MajorRemoval);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthStore);

  protected readonly degreeLevels = DEGREE_LEVELS;
  protected readonly degreeLevelLabel = degreeLevelLabel;
  protected readonly formatDate = formatThaiDate;

  /**
   * The filters live in the URL (replaced, not pushed) so "ย้อนกลับ" from a curriculum's pages
   * brings the list back as it was. Read from the snapshot so the first request is already filtered.
   */
  private readonly initialQuery = inject(ActivatedRoute).snapshot.queryParamMap;

  protected readonly search = signal(this.initialQuery.get('search') ?? '');
  protected readonly degreeLevel = signal<DegreeLevel | ''>(
    DEGREE_LEVELS.find((level) => level.value === this.initialQuery.get('degreeLevel'))?.value ??
      '',
  );
  private readonly searchTerm = debouncedSignal(this.search);

  protected readonly filters = computed(() => ({
    search: this.searchTerm().trim() || null,
    degreeLevel: this.degreeLevel() || null,
  }));

  protected readonly curriculums = resource({
    params: () => this.filters(),
    loader: ({ params }) => this.api.getAll({ ...params, pageIndex: 1, pageSize: 100 }),
  });

  protected readonly rows = computed(() => this.curriculums.value()?.data ?? []);
  protected readonly loadError = computed(() =>
    this.curriculums.error()
      ? getApiErrorMessage(this.curriculums.error(), 'โหลดข้อมูลหลักสูตรไม่สำเร็จ')
      : '',
  );
  /** Read out by screen readers; the live region stays in the page so each change is announced. */
  protected readonly statusMessage = computed(() =>
    this.curriculums.isLoading() ? 'กำลังโหลดข้อมูล...' : `พบ ${this.rows().length} รายการ`,
  );

  protected readonly majors = resource({
    loader: () =>
      fetchAllPages((pageIndex) => this.majorApi.getAll({ pageIndex, pageSize: MAJORS_PAGE_SIZE })),
  });

  /** value() throws while the resource is in error, so read it only when there is one. */
  private readonly majorList = computed<Major[]>(() =>
    this.majors.hasValue() ? this.majors.value() : [],
  );

  /** Majors of each curriculum, in the order set on the majors page. */
  protected readonly majorsByCurriculum = computed(() => {
    const groups = new Map<number, Major[]>();
    for (const major of this.majorList()) {
      const group = groups.get(major.curriculumId) ?? [];
      group.push(major);
      groups.set(major.curriculumId, group);
    }
    for (const group of groups.values()) group.sort((a, b) => a.sortOrder - b.sortOrder);
    return groups;
  });

  protected readonly majorsError = computed(() =>
    this.majors.error()
      ? getApiErrorMessage(this.majors.error(), 'โหลดข้อมูลวิชาเอก / สาขาไม่สำเร็จ')
      : '',
  );

  protected readonly tableGroups = computed<CurriculumGroup[]>(() =>
    this.rows().map((curriculum) => {
      const majors = this.majorsByCurriculum().get(curriculum.curriculumId);
      return {
        curriculum,
        rows: (majors?.length ? majors : [null]).map((major) => ({
          major,
          degree: fullDegreeNames(curriculum, major),
        })),
      };
    }),
  );

  protected readonly formOpen = signal(false);
  protected readonly editing = signal<Curriculum | null>(null);
  protected readonly documentsOpen = signal(false);
  private readonly documentsMajorId = signal<number | null>(null);
  /** Read from the loaded list, so the dialog follows the reload after its files change. */
  protected readonly documentsMajor = computed(
    () => this.majorList().find((major) => major.majorId === this.documentsMajorId()) ?? null,
  );

  constructor() {
    effect(() => {
      const { search, degreeLevel } = this.filters();
      void this.router.navigate([], {
        queryParams: { search: search ?? undefined, degreeLevel: degreeLevel ?? undefined },
        queryParamsHandling: 'merge',
        replaceUrl: true,
      });
    });
  }

  protected openDocuments(major: Major): void {
    this.documentsMajorId.set(major.majorId);
    this.documentsOpen.set(true);
  }

  protected async removeMajor(major: Major): Promise<void> {
    if (await this.majorRemoval.remove(major)) this.majors.reload();
  }

  protected openCreate(): void {
    this.editing.set(null);
    this.formOpen.set(true);
  }

  protected openEdit(item: Curriculum): void {
    this.editing.set(item);
    this.formOpen.set(true);
  }

  protected onSaved(): void {
    this.curriculums.reload();
  }

  protected async remove(item: Curriculum): Promise<void> {
    const ok = await this.confirm.confirm({
      title: 'ลบหลักสูตร',
      message: `ต้องการลบหลักสูตร “${item.curriculumNameTh}” หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.api.remove(item.curriculumId);
      this.toast.success('ลบหลักสูตรแล้ว');
      this.curriculums.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ อาจมีข้อมูลอื่นใช้งานหลักสูตรนี้อยู่'));
    }
  }
}
