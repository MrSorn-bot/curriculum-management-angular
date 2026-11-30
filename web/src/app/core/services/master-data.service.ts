import { Injectable, inject } from '@angular/core';

import * as M from '../models';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class MajorMasterApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.MajorMasterQueryParams) {
    return this.api.get<M.PagedResult<M.MajorMaster>>('MajorMasters', params);
  }
  getById(id: number) {
    return this.api.get<M.MajorMaster>(`MajorMasters/${id}`);
  }
  create(payload: M.SaveMajorMasterRequest) {
    return this.api.post<M.MajorMaster>('MajorMasters', payload);
  }
  update(id: number, payload: M.SaveMajorMasterRequest) {
    return this.api.put<M.MajorMaster>(`MajorMasters/${id}`, payload);
  }
  remove(id: number) {
    return this.api.delete<void>(`MajorMasters/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class CourseCategoryApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.CourseCategoryQueryParams) {
    return this.api.get<M.PagedResult<M.CourseCategory>>('CourseCategories', params);
  }
  getById(id: number) {
    return this.api.get<M.CourseCategory>(`CourseCategories/${id}`);
  }
  create(payload: M.SaveCourseCategoryRequest) {
    return this.api.post<M.CourseCategory>('CourseCategories', payload);
  }
  update(id: number, payload: M.SaveCourseCategoryRequest) {
    return this.api.put<M.CourseCategory>(`CourseCategories/${id}`, payload);
  }
  reorder(id: number, newOrder: number) {
    return this.api.put<void>(`CourseCategories/${id}/reorder`, { newOrder });
  }
  remove(id: number) {
    return this.api.delete<void>(`CourseCategories/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class ComponentTypeApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.ComponentTypeQueryParams) {
    return this.api.get<M.PagedResult<M.ComponentType>>('ComponentTypes', params);
  }
  getById(id: number) {
    return this.api.get<M.ComponentType>(`ComponentTypes/${id}`);
  }
  create(payload: M.CreateComponentTypeRequest) {
    return this.api.post<M.ComponentType>('ComponentTypes', payload);
  }
  update(id: number, payload: M.UpdateComponentTypeRequest) {
    return this.api.put<void>(`ComponentTypes/${id}`, payload);
  }
  reorder(id: number, newOrder: number) {
    return this.api.put<void>(`ComponentTypes/${id}/reorder`, { newOrder });
  }
  remove(id: number) {
    return this.api.delete<void>(`ComponentTypes/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class GroupTypeApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.GroupTypeQueryParams) {
    return this.api.get<M.PagedResult<M.GroupType>>('GroupTypes', params);
  }
  getById(id: number) {
    return this.api.get<M.GroupType>(`GroupTypes/${id}`);
  }
  create(payload: M.CreateGroupTypeRequest) {
    return this.api.post<M.GroupType>('GroupTypes', payload);
  }
  update(id: number, payload: M.UpdateGroupTypeRequest) {
    return this.api.put<void>(`GroupTypes/${id}`, payload);
  }
  reorder(id: number, newOrder: number) {
    return this.api.put<void>(`GroupTypes/${id}/reorder`, { newOrder });
  }
  remove(id: number) {
    return this.api.delete<void>(`GroupTypes/${id}`);
  }
}
