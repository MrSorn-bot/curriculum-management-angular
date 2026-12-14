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

import { ComponentGroupApi } from '../../core/services/component-group.service';
import { MajorApi } from '../../core/services/major.service';
import { ComponentTypeApi } from '../../core/services/master-data.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { splitStoredFilePaths } from '../../core/utils/files';
import { toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb, BreadcrumbItem } from '../../shared/ui/breadcrumb';
import { DocumentViewer } from '../../shared/ui/document-viewer';
import { Icon } from '../../shared/ui/icon';
import { PdfActions } from '../../shared/ui/pdf-actions';
import { accentColor } from '../../shared/ui/pie-chart';

@Component({
  selector: 'app-major-component-types',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, BackButton, Breadcrumb, DocumentViewer, Icon, PdfActions],
  templateUrl: './major-component-types.html',
})
export class MajorComponentTypes {
  readonly majorId = input.required<string>();

  private readonly majorApi = inject(MajorApi);
  private readonly componentTypeApi = inject(ComponentTypeApi);
  private readonly groupApi = inject(ComponentGroupApi);

  protected readonly id = computed(() => toNumberOrNull(this.majorId()));
  protected readonly search = signal('');

  protected readonly data = resource({
    params: () => this.id(),
    loader: async ({ params: majorId }) => {
      if (!majorId) throw new Error('ไม่พบข้อมูลวิชาเอก / สาขา');
      const [major, types, groups] = await Promise.all([
        this.majorApi.getById(majorId),
        this.componentTypeApi.getAll({ pageIndex: 1, pageSize: 200 }),
        this.groupApi.getAll({ majorId, pageIndex: 1, pageSize: 500 }),
      ]);
      return { major, types: types.data, groups: groups.data };
    },
  });

  /** `value()` throws while the resource is in an error state; read this instead. */
  protected readonly loaded = computed(() =>
    this.data.hasValue() ? this.data.value() : undefined,
  );
  protected readonly major = computed(() => this.loaded()?.major ?? null);
  /** Parent page for "ย้อนกลับ": the curriculum's majors once the major has loaded. */
  protected readonly backLink = computed(() => {
    const major = this.major();
    return major ? ['/curriculums', major.curriculumId, 'majors'] : ['/curriculums'];
  });
  protected readonly errorMessage = computed(() =>
    this.data.error() ? getApiErrorMessage(this.data.error(), 'ไม่สามารถโหลดหมวดวิชาได้') : '',
  );

  protected readonly documents = computed(() => {
    const major = this.major();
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

  protected readonly summaries = computed(() => {
    const value = this.loaded();
    if (!value) return [];
    const keyword = this.search().trim().toLocaleLowerCase('th');
    return [...value.types]
      .sort((a, b) => a.sortOrder - b.sortOrder)
      .map((type, index) => {
        const groups = value.groups.filter((g) => g.componentTypeId === type.componentTypeId);
        return {
          ...type,
          color: accentColor(index),
          groupCount: groups.length,
          minCredits: groups.reduce((sum, g) => sum + Number(g.minCredits || 0), 0),
        };
      })
      .filter((t) => !keyword || t.componentTypeNameTh.toLocaleLowerCase('th').includes(keyword));
  });

  protected readonly totalGroups = computed(() => this.loaded()?.groups.length ?? 0);
  protected readonly pdfPath = computed(() => `majors/${this.id()}/structure`);

  protected readonly breadcrumb = computed<BreadcrumbItem[]>(() => {
    const major = this.major();
    return [
      { label: 'หลักสูตร', link: '/curriculums' },
      {
        label: 'วิชาเอก / สาขา',
        link: major ? ['/curriculums', major.curriculumId, 'majors'] : '/majors',
      },
      { label: 'หมวดวิชา' },
    ];
  });

  protected readonly viewerOpen = signal(false);
}
