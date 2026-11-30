import { Injectable, inject } from '@angular/core';

import * as M from '../models';
import { ApiClient, toFileFormData } from './api-client';

@Injectable({ providedIn: 'root' })
export class CurriculumApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.CurriculumQueryParams) {
    return this.api.get<M.PagedResult<M.Curriculum>>('Curriculums', params);
  }
  getById(id: number) {
    return this.api.get<M.Curriculum>(`Curriculums/${id}`);
  }
  create(payload: M.CreateCurriculumRequest) {
    return this.api.post<M.Curriculum>('Curriculums', payload);
  }
  update(id: number, payload: M.UpdateCurriculumRequest) {
    return this.api.put<void>(`Curriculums/${id}`, payload);
  }
  remove(id: number) {
    return this.api.delete<void>(`Curriculums/${id}`);
  }
  /** Replaces the curriculum's single TQF2 (มคอ.2) file. */
  uploadTqf2File(id: number, file: File) {
    return this.api.post<M.Curriculum>(`Curriculums/${id}/tqf2-files`, toFileFormData([file]));
  }
  deleteTqf2File(id: number, filePath: string) {
    return this.api.delete<M.Curriculum>(`Curriculums/${id}/tqf2-files`, { filePath });
  }
}
