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
import { Router, RouterLink } from '@angular/router';

import { ComponentCourse, ComponentGroup, CurriculumTransfer } from '../../core/models';
import { ComponentCourseApi, ComponentGroupApi } from '../../core/services/component-group.service';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { MajorApi } from '../../core/services/major.service';
import { CurriculumTransferApi } from '../../core/services/transfer.service';
import { fetchAllPages, splitStoredFilePaths, storedFileName } from '../../core/utils/files';
import {
  courseReference,
  degreeLevelLabel,
  formatThaiDate,
  fullDegreeNames,
} from '../../core/utils/labels';
import { toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb } from '../../shared/ui/breadcrumb';
import { DocumentItem, DocumentViewer } from '../../shared/ui/document-viewer';
import { Icon } from '../../shared/ui/icon';
import { PieChart, PieChartItem, accentColor } from '../../shared/ui/pie-chart';

interface GroupView extends ComponentGroup {
  courses: ComponentCourse[];
  courseCredits: number;
}

interface ComponentView {
  name: string;
  color: string;
  minCredits: number;
  groups: GroupView[];
}

@Component({
  selector: 'app-browse-curriculum-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, BackButton, Breadcrumb, DocumentViewer, Icon, PieChart],
  templateUrl: './browse-curriculum-detail.html',
})
export class BrowseCurriculumDetail {
  readonly id = input.required<string>();
  /** `?majorId=` keeps the selected major in the URL so it can be shared. */
  readonly majorId = input<string>();

  private readonly router = inject(Router);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly majorApi = inject(MajorApi);
  private readonly transferApi = inject(CurriculumTransferApi);
  private readonly groupApi = inject(ComponentGroupApi);
  private readonly courseLinkApi = inject(ComponentCourseApi);

  protected readonly levelLabel = degreeLevelLabel;
  protected readonly formatDate = formatThaiDate;
  protected readonly fileName = storedFileName;
  protected readonly codeOf = (c: ComponentCourse) =>
    courseReference(c.courseId, c.courseCode, c.courseType);

  private readonly curriculumId = computed(() => toNumberOrNull(this.id()) ?? 0);

  protected readonly base = resource({
    params: () => this.curriculumId(),
    loader: async ({ params: curriculumId }) => {
      if (!curriculumId) throw new Error('รหัสหลักสูตรไม่ถูกต้อง');
      const safeTransfers = (query: object) =>
        this.transferApi.getAll({ ...query, status: 'ACTIVE', pageSize: 100 }).then(
          (p) => p.data,
          (error: unknown) => {
            console.warn('Related curriculum transfers unavailable', error);
            return [] as CurriculumTransfer[];
          },
        );
      const [curriculum, majors, asOld, asNew] = await Promise.all([
        this.curriculumApi.getById(curriculumId),
        fetchAllPages((pageIndex) =>
          this.majorApi.getAll({ curriculumId, pageIndex, pageSize: 100 }),
        ),
        safeTransfers({ oldCurriculumId: curriculumId }),
        safeTransfers({ newCurriculumId: curriculumId }),
      ]);
      const transfers = new Map<number, CurriculumTransfer>();
      for (const t of [...asOld, ...asNew]) transfers.set(t.curriculumTransferId, t);
      return { curriculum, majors, transfers: [...transfers.values()] };
    },
  });

  /** `value()` throws while the resource is in an error state; read this instead. */
  protected readonly baseValue = computed(() =>
    this.base.hasValue() ? this.base.value() : undefined,
  );
  /** `value()` throws while the resource is in an error state; read this instead. */
  protected readonly structureValue = computed(() =>
    this.structure.hasValue() ? this.structure.value() : undefined,
  );
  protected readonly curriculum = computed(() => this.baseValue()?.curriculum ?? null);
  protected readonly majors = computed(() => this.baseValue()?.majors ?? []);
  protected readonly selectedMajor = computed(() => {
    const requested = toNumberOrNull(this.majorId());
    return this.majors().find((m) => m.majorId === requested) ?? this.majors().at(0) ?? null;
  });
  /** The degree of the selected major, so it changes with the major buttons. */
  protected readonly degree = computed(() => {
    const curriculum = this.curriculum();
    return curriculum && fullDegreeNames(curriculum, this.selectedMajor());
  });

  protected readonly structure = resource({
    params: () => this.selectedMajor()?.majorId,
    loader: async ({ params: majorId }) => {
      const groups = await fetchAllPages((pageIndex) =>
        this.groupApi.getAll({
          majorId,
          pageIndex,
          pageSize: 100,
          sortBy: 'sortOrder',
          sortDirection: 'asc',
        }),
      );
      const courses = await Promise.all(
        groups.map((g) =>
          fetchAllPages((pageIndex) =>
            this.courseLinkApi.getAll({
              componentGroupId: g.componentGroupId,
              pageIndex,
              pageSize: 100,
              sortBy: 'courseCode',
              sortDirection: 'asc',
            }),
          ),
        ),
      );
      return groups.map((g, i): GroupView => {
        const list = courses[i] ?? [];
        return { ...g, courses: list, courseCredits: list.reduce((s, c) => s + c.credit, 0) };
      });
    },
  });

  protected readonly components = computed<ComponentView[]>(() => {
    const map = new Map<string, GroupView[]>();
    for (const g of this.structureValue() ?? []) {
      const list = map.get(g.componentTypeNameTh) ?? [];
      list.push(g);
      map.set(g.componentTypeNameTh, list);
    }
    return [...map.entries()].map(([name, groups], index) => ({
      name,
      groups,
      color: accentColor(index),
      minCredits: groups.reduce((s, g) => s + g.minCredits, 0),
    }));
  });

  protected readonly chartItems = computed<PieChartItem[]>(() => {
    const items = this.components()
      .map((c) => ({ name: c.name, credits: c.minCredits }))
      .filter((c) => c.credits > 0);
    const total = items.reduce((s, c) => s + c.credits, 0);
    return total > 0 ? items.map((c) => ({ ...c, percentage: (c.credits / total) * 100 })) : [];
  });

  protected readonly majorDocs = computed<DocumentItem[]>(() => {
    const m = this.selectedMajor();
    return [
      ...splitStoredFilePaths(m?.tqf2FilePaths).map((filePath) => ({
        filePath,
        categoryLabel: 'มคอ.2',
      })),
      ...splitStoredFilePaths(m?.careerFilePaths).map((filePath) => ({
        filePath,
        categoryLabel: 'แนวทางอาชีพ',
      })),
    ];
  });

  protected readonly transferDocs = computed(() =>
    (this.baseValue()?.transfers ?? []).map((t) => ({
      transfer: t,
      files: splitStoredFilePaths(t.comparisonFilePaths),
    })),
  );

  /**
   * Component/group panels that are open, keyed "c:<name>" / "g:<id>". Each loaded structure
   * starts with its first component open, as a real entry the user can close like any other.
   */
  protected readonly expanded = linkedSignal<ComponentView[], ReadonlySet<string>>({
    source: this.components,
    computation: (components) => {
      const first = components.at(0);
      return new Set(first ? [`c:${first.name}`] : []);
    },
  });

  protected readonly viewerOpen = signal(false);
  protected readonly viewerTitle = signal('');
  protected readonly viewerDocs = signal<DocumentItem[]>([]);
  protected readonly viewerPath = signal<string | null>(null);

  protected selectMajor(majorId: number): void {
    void this.router.navigate([], { queryParams: { majorId }, replaceUrl: true });
  }

  protected isOpen(key: string): boolean {
    return this.expanded().has(key);
  }

  protected toggle(key: string): void {
    this.expanded.update((current) => {
      const next = new Set(current);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  }

  protected openDocs(title: string, docs: DocumentItem[], initial: string | null = null): void {
    if (!docs.length) return;
    this.viewerTitle.set(title);
    this.viewerDocs.set(docs);
    this.viewerPath.set(initial);
    this.viewerOpen.set(true);
  }

  protected openTransferDocs(t: CurriculumTransfer, files: string[], path: string): void {
    this.openDocs(
      `เทียบหลักสูตร ${t.oldCurriculumCode} (${t.oldCurriculumYear}) → ${t.newCurriculumCode} (${t.newCurriculumYear})`,
      files.map((filePath) => ({ filePath, categoryLabel: 'เทียบหลักสูตร' })),
      path,
    );
  }
}
