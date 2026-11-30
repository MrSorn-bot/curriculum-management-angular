import { ChangeDetectionStrategy, Component, computed, input, model, output } from '@angular/core';

import { Course } from '../../core/models';
import {
  courseReference,
  courseTypeLabel,
  statusLabel,
  totalCourseHours,
  usesSingleHours,
} from '../../core/utils/labels';
import { Modal } from '../../shared/ui/modal';

@Component({
  selector: 'app-course-detail-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Modal],
  template: `
    @if (course(); as c) {
      <app-modal [(open)]="open" [heading]="c.courseNameTh" [description]="code()" size="lg">
        <dl class="grid gap-4 sm:grid-cols-2">
          <div>
            <dt class="text-sm text-slate-600">ชื่อภาษาอังกฤษ</dt>
            <dd class="font-medium">{{ c.courseNameEn || '-' }}</dd>
          </div>
          <div>
            <dt class="text-sm text-slate-600">ประเภทรายวิชา</dt>
            <dd class="font-medium">{{ c.courseCategoryNameTh }}</dd>
          </div>
          <div>
            <dt class="text-sm text-slate-600">วิชาเอก / สาขาเจ้าของ</dt>
            <dd class="font-medium">{{ c.majorMasterNameTh || '-' }}</dd>
          </div>
          <div>
            <dt class="text-sm text-slate-600">ประเภท / สถานะ</dt>
            <dd class="font-medium">{{ typeLabel(c.courseType) }} · {{ status(c.status) }}</dd>
          </div>
          <div>
            <dt class="text-sm text-slate-600">ปีรายวิชา</dt>
            <dd class="font-medium">{{ c.courseYear ?? '-' }}</dd>
          </div>
          <div>
            <dt class="text-sm text-slate-600">หน่วยกิต / ชั่วโมง</dt>
            <dd class="font-medium">
              {{ c.credit }} หน่วยกิต ·
              @if (singleHours()) {
                ฝึกงาน {{ c.practiceHours }} ชม.
              } @else {
                บรรยาย {{ c.lectureHours }} / ปฏิบัติ {{ c.practiceHours }} / ศึกษาด้วยตนเอง
                {{ c.selfStudyHours }} (รวม {{ hours() }})
              }
            </dd>
          </div>
          <div class="sm:col-span-2">
            <dt class="text-sm text-slate-600">คำอธิบายรายวิชา (ไทย)</dt>
            <dd class="whitespace-pre-line">{{ c.descriptionTh || '-' }}</dd>
          </div>
          <div class="sm:col-span-2">
            <dt class="text-sm text-slate-600">คำอธิบายรายวิชา (อังกฤษ)</dt>
            <dd class="whitespace-pre-line">{{ c.descriptionEn || '-' }}</dd>
          </div>
        </dl>
        <ng-container modal-footer>
          <button type="button" class="btn btn-secondary" (click)="open.set(false)">ปิด</button>
          @if (canEdit()) {
            <button type="button" class="btn btn-primary" (click)="edit.emit(c)">แก้ไข</button>
          }
        </ng-container>
      </app-modal>
    }
  `,
})
export class CourseDetailDialog {
  readonly open = model(false);
  readonly course = input<Course | null>(null);
  readonly canEdit = input(false);
  readonly edit = output<Course>();

  protected readonly typeLabel = courseTypeLabel;
  protected readonly status = statusLabel;
  protected readonly code = computed(() => {
    const c = this.course();
    return c ? courseReference(c.courseId, c.courseCode, c.courseType) : '';
  });
  protected readonly singleHours = computed(() => usesSingleHours(this.course()?.courseType ?? 0));
  protected readonly hours = computed(() => {
    const c = this.course();
    return c ? totalCourseHours(c) : 0;
  });
}
