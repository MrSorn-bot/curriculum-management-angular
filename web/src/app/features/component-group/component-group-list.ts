import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  resource,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { ComponentGroup, ComponentGroupQueryParams } from '../../core/models';
import { ComponentGroupApi } from '../../core/services/component-group.service';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { MajorApi } from '../../core/services/major.service';
import { ComponentTypeApi, GroupTypeApi } from '../../core/services/master-data.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { splitStoredFilePaths } from '../../core/utils/files';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb, BreadcrumbItem } from '../../shared/ui/breadcrumb';
import { DocumentViewer } from '../../shared/ui/document-viewer';
import { Icon } from '../../shared/ui/icon';

type SortBy = NonNullable<ComponentGroupQueryParams['sortBy']>;

@Component({
  selector: 'app-component-group-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, BackButton, Breadcrumb, DocumentViewer, Icon],
  templateUrl: './component-group-list.html',
})
export class ComponentGroupList {
  readonly majorId = input<string>();
  readonly componentTypeId = input<string>();

  private readonly groupApi = inject(ComponentGroupApi);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly majorApi = inject(MajorApi);
  private readonly componentTypeApi = inject(ComponentTypeApi);
  private readonly groupTypeApi = inject(GroupTypeApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly ctxMajorId = computed(() => toNumberOrNull(this.majorId()));
  protected readonly ctxTypeId = computed(() => toNumberOrNull(this.componentTypeId()));

  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly filterCurriculumId = signal<number | null>(null);
  protected readonly filterMajorId = signal<number | null>(null);
  protected readonly filterTypeId = signal<number | null>(null);
  protected readonly filterGroupTypeId = signal<number | null>(null);
  protected readonly sortBy = signal<SortBy>('sortOrder');
  protected readonly sortDirection = signal<'asc' | 'desc'>('asc');
  protected readonly reorderingId = signal<number | null>(null);
  protected readonly viewerOpen = signal(false);

  protected readonly masters = resource({
    loader: async () => {
      const [curriculums, componentTypes, groupTypes] = await Promise.all([
        this.curriculumApi.getAll({ pageIndex: 1, pageSize: 200 }),
        this.componentTypeApi.getAll({ pageIndex: 1, pageSize: 200 }),
        this.groupTypeApi.getAll({ pageIndex: 1, pageSize: 500 }),
      ]);
      return {
        curriculums: curriculums.data,
        componentTypes: componentTypes.data,
        groupTypes: groupTypes.data,
      };
    },
  });

  protected readonly contextMajor = resource({
    params: () => this.ctxMajorId() ?? undefined,
    loader: ({ params }) => this.majorApi.getById(params),
  });

  protected readonly filterMajors = resource({
    params: () => this.filterCurriculumId() ?? undefined,
    loader: async ({ params }) =>
      (await this.majorApi.getAll({ curriculumId: params, pageIndex: 1, pageSize: 200 })).data,
  });

  protected readonly effectiveTypeId = computed(() => this.ctxTypeId() ?? this.filterTypeId());

  protected readonly contextType = computed(
    () =>
      this.masters.value()?.componentTypes.find((t) => t.componentTypeId === this.ctxTypeId()) ??
      null,
  );

  protected readonly groupTypeOptions = computed(() => {
    const all = this.masters.value()?.groupTypes ?? [];
    const typeId = this.effectiveTypeId();
    return typeId ? all.filter((g) => g.componentTypeId === typeId) : all;
  });

  protected readonly groups = resource({
    params: () => ({
      curriculumId: this.ctxMajorId() ? null : this.filterCurriculumId(),
      majorId: this.ctxMajorId() ?? this.filterMajorId(),
      componentTypeId: this.effectiveTypeId(),
      groupTypeId: this.filterGroupTypeId(),
      search: this.searchTerm().trim() || null,
      sortBy: this.sortBy(),
      sortDirection: this.sortDirection(),
    }),
    loader: async ({ params }) =>
      (await this.groupApi.getAll({ ...params, pageIndex: 1, pageSize: 200 })).data,
  });

  protected readonly rows = computed(() => this.groups.value() ?? []);
  protected readonly orderOptions = computed(() => this.rows().map((_, i) => i + 1));
  protected readonly canReorder = computed(
    () => this.auth.isStaff() && !!this.ctxMajorId() && !!this.ctxTypeId(),
  );

  protected readonly heading = computed(() => {
    if (this.ctxTypeId()) return `กลุ่มวิชาใน${this.contextType()?.componentTypeNameTh ?? 'หมวดวิชา'}`;
    if (this.ctxMajorId()) return 'กลุ่มวิชาในวิชาเอก / สาขา';
    return 'กลุ่มวิชาในโครงสร้างหลักสูตร';
  });

  protected readonly documents = computed(() => {
    const major = this.contextMajor.value();
    return [
      ...splitStoredFilePaths(major?.tqf2FilePaths).map((filePath) => ({
        filePath,
        categoryLabel: 'มคอ.2',
      })),
      ...splitStoredFilePaths(major?.careerFilePaths).map((filePath) => ({
        filePath,
        categoryLabel: 'แนวทางอาชีพ',
      })),
    ];
  });

  protected readonly breadcrumb = computed<BreadcrumbItem[]>(() => {
    const major = this.contextMajor.value();
    if (!major) return [];
    const items: BreadcrumbItem[] = [
      { label: 'หลักสูตร', link: '/curriculums' },
      { label: 'วิชาเอก / สาขา', link: ['/curriculums', major.curriculumId, 'majors'] },
    ];
    if (this.ctxTypeId()) {
      items.push({ label: 'หมวดวิชา', link: ['/majors', major.majorId, 'component-types'] });
      items.push({ label: this.contextType()?.componentTypeNameTh ?? 'กลุ่มวิชา' });
    } else {
      items.push({ label: 'กลุ่มวิชา' });
    }
    return items;
  });

  /** Parent page for "ย้อนกลับ"; only the nested routes (inside a major) have one. */
  protected readonly backLink = computed(() => {
    const majorId = this.ctxMajorId();
    if (!majorId) return null;
    if (this.ctxTypeId()) return ['/majors', majorId, 'component-types'];
    const major = this.contextMajor.hasValue() ? this.contextMajor.value() : undefined;
    // The curriculum is only known once the major has loaded.
    return major ? ['/curriculums', major.curriculumId, 'majors'] : ['/curriculums'];
  });

  protected readonly createQuery = computed(() => ({
    majorId: this.ctxMajorId() ?? this.filterMajorId() ?? undefined,
    componentTypeId: this.effectiveTypeId() ?? undefined,
  }));

  protected setCurriculum(value: unknown): void {
    this.filterCurriculumId.set(toNumberOrNull(value));
    this.filterMajorId.set(null);
  }

  protected setComponentType(value: unknown): void {
    this.filterTypeId.set(toNumberOrNull(value));
    this.filterGroupTypeId.set(null);
  }

  protected readonly toNumber = toNumberOrNull;

  protected clearFilters(): void {
    this.search.set('');
    this.filterTypeId.set(null);
    this.filterGroupTypeId.set(null);
    this.sortBy.set('sortOrder');
    this.sortDirection.set('asc');
    this.filterCurriculumId.set(null);
    this.filterMajorId.set(null);
  }

  protected async reorder(item: ComponentGroup, value: string): Promise<void> {
    const newOrder = Number(value);
    if (newOrder === item.sortOrder || this.reorderingId() !== null) return;
    this.reorderingId.set(item.componentGroupId);
    try {
      await this.groupApi.reorder(item.componentGroupId, newOrder);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'จัดลำดับกลุ่มวิชาไม่สำเร็จ'));
    } finally {
      this.reorderingId.set(null);
      this.groups.reload();
    }
  }

  protected async remove(item: ComponentGroup): Promise<void> {
    const ok = await this.confirm.confirm({
      message: `ต้องการลบกลุ่มวิชา “${item.groupTypeNameTh}” หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.groupApi.remove(item.componentGroupId);
      this.toast.success('ลบข้อมูลสำเร็จ');
      this.groups.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ อาจมีรายวิชาใช้งานอยู่'));
    }
  }
}
