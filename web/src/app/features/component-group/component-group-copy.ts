import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  resource,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';

import { CopyCandidate, CopyCourse } from '../../core/models';
import { NavigationHistory } from '../../core/navigation/navigation-history';
import { ComponentGroupApi } from '../../core/services/component-group.service';
import { MajorApi } from '../../core/services/major.service';
import { ComponentTypeApi } from '../../core/services/master-data.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb, BreadcrumbItem } from '../../shared/ui/breadcrumb';

type CourseStatus = 'new' | 'existing' | 'repeat';

interface CourseRow extends CopyCourse {
  status: CourseStatus;
  /** Group whose copy of the course causes this one to be skipped. */
  conflictGroupName: string | null;
}

interface GroupPlan {
  group: CopyCandidate;
  rows: CourseRow[];
}

/** `0` means "all groups of this component type". */
const ALL_GROUPS = 0;

@Component({
  selector: 'app-component-group-copy',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [BackButton, Breadcrumb],
  templateUrl: './component-group-copy.html',
})
export class ComponentGroupCopy {
  readonly majorId = input.required<string>();
  readonly componentTypeId = input<string>();

  private readonly router = inject(Router);
  private readonly history = inject(NavigationHistory);
  private readonly groupApi = inject(ComponentGroupApi);
  private readonly majorApi = inject(MajorApi);
  private readonly componentTypeApi = inject(ComponentTypeApi);
  private readonly toast = inject(ToastService);

  protected readonly ALL = ALL_GROUPS;
  protected readonly targetId = computed(() => toNumberOrNull(this.majorId()) ?? 0);
  protected readonly typeId = computed(() => toNumberOrNull(this.componentTypeId()));
  protected readonly saving = signal(false);

  protected readonly data = resource({
    params: () => ({ majorId: this.targetId(), typeId: this.typeId() }),
    loader: async ({ params }) => {
      const [major, preview, componentType] = await Promise.all([
        this.majorApi.getById(params.majorId),
        this.groupApi.getCopyPreview(params.majorId),
        params.typeId ? this.componentTypeApi.getById(params.typeId) : Promise.resolve(null),
      ]);
      return { major, preview, componentType };
    },
  });

  protected readonly major = computed(() => this.data.value()?.major ?? null);
  protected readonly componentType = computed(() => this.data.value()?.componentType ?? null);

  protected readonly sources = computed(() => {
    const typeId = this.typeId();
    return (this.data.value()?.preview.sources ?? [])
      .map((s) => ({
        ...s,
        groups: s.groups.filter((g) => !typeId || g.componentTypeId === typeId),
      }))
      .filter((s) => s.groups.length > 0);
  });

  protected readonly sourceMajorId = linkedSignal<number | null>(
    () => this.sources()[0]?.majorId ?? null,
  );
  protected readonly selectedSource = computed(
    () => this.sources().find((s) => s.majorId === this.sourceMajorId()) ?? null,
  );
  protected readonly sourceGroups = computed(() => this.selectedSource()?.groups ?? []);

  protected readonly groupTypeId = linkedSignal<number | null>(() => {
    const groups = this.sourceGroups();
    if (groups.length === 1) return groups[0]?.groupTypeId ?? null;
    return groups.length ? ALL_GROUPS : null;
  });

  protected readonly selectedGroups = computed(() => {
    const id = this.groupTypeId();
    return id === ALL_GROUPS
      ? this.sourceGroups()
      : this.sourceGroups().filter((g) => g.groupTypeId === id);
  });

  /** Mirrors the backend rule: a course appears at most once per major. */
  protected readonly plan = computed<GroupPlan[]>(() => {
    const firstSeenIn = new Map<number, string>();
    return this.selectedGroups().map((group) => ({
      group,
      rows: (group.courses ?? []).map((course): CourseRow => {
        if (course.existingGroupTypeNameTh) {
          return {
            ...course,
            status: 'existing',
            conflictGroupName: course.existingGroupTypeNameTh,
          };
        }
        const seenIn = firstSeenIn.get(course.courseId);
        if (seenIn) return { ...course, status: 'repeat', conflictGroupName: seenIn };
        firstSeenIn.set(course.courseId, group.groupTypeNameTh);
        return { ...course, status: 'new', conflictGroupName: null };
      }),
    }));
  });

  protected readonly totals = computed(() => {
    const rows = this.plan().flatMap((p) => p.rows);
    return {
      newGroups: this.selectedGroups().filter((g) => !g.alreadyExistsInTarget).length,
      newCourses: rows.filter((r) => r.status === 'new').length,
      skipped: rows.filter((r) => r.status !== 'new').length,
    };
  });

  protected readonly canConfirm = computed(
    () => !this.saving() && this.selectedGroups().length > 0 && this.groupTypeId() !== null,
  );

  protected readonly backLink = computed((): (string | number)[] => {
    const typeId = this.typeId();
    return typeId
      ? ['/majors', this.targetId(), 'component-types', typeId, 'groups']
      : ['/majors', this.targetId(), 'component-types'];
  });

  /** Cancel and after-save: back to the page the copy was opened from. */
  protected async back(): Promise<void> {
    await this.history.back(this.router.createUrlTree(this.backLink()));
  }

  protected readonly breadcrumb = computed<BreadcrumbItem[]>(() => {
    const major = this.major();
    return [
      { label: 'หลักสูตร', link: '/curriculums' },
      {
        label: 'วิชาเอก / สาขา',
        link: major ? ['/curriculums', major.curriculumId, 'majors'] : '/curriculums',
      },
      {
        label: this.componentType()?.componentTypeNameTh ?? 'กลุ่มวิชา',
        link: this.backLink(),
      },
      { label: 'คัดลอกจากวิชาเอกอื่น' },
    ];
  });

  protected async confirmCopy(): Promise<void> {
    const sourceId = this.sourceMajorId();
    const groupTypeId = this.groupTypeId();
    if (!this.canConfirm() || !sourceId || groupTypeId === null) return;
    this.saving.set(true);
    try {
      const result = await this.groupApi.copyStructure(
        sourceId,
        this.targetId(),
        groupTypeId,
        this.typeId(),
      );
      this.toast.success(result.message || 'คัดลอกกลุ่มวิชาสำเร็จ');
      await this.back();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'คัดลอกกลุ่มวิชาไม่สำเร็จ'));
    } finally {
      this.saving.set(false);
    }
  }
}
