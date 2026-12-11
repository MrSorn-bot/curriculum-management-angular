import { Injectable, inject } from '@angular/core';

import { Major } from '../../core/models';
import { MajorApi } from '../../core/services/major.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';

/** Removing a major from its curriculum, the same way from every list that offers it. */
@Injectable({ providedIn: 'root' })
export class MajorRemoval {
  private readonly api = inject(MajorApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  /** Asks first, then deletes and reports the result; true when the major was deleted. */
  async remove(major: Major): Promise<boolean> {
    const ok = await this.confirm.confirm({
      title: 'ลบวิชาเอก / สาขา',
      message: `ต้องการลบสาขา “${major.majorNameTh}” ออกจากหลักสูตรนี้หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return false;
    try {
      await this.api.remove(major.majorId);
      this.toast.success('ลบสาขาวิชาออกจากหลักสูตรสำเร็จ');
      return true;
    } catch (error) {
      this.toast.error(
        getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ อาจมีโครงสร้างหลักสูตรหรือข้อมูลอื่นใช้งานสาขานี้อยู่'),
      );
      return false;
    }
  }
}
