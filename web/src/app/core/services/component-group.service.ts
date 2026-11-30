import { Injectable, inject } from '@angular/core';

import * as M from '../models';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class ComponentGroupApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.ComponentGroupQueryParams) {
    return this.api.get<M.PagedResult<M.ComponentGroup>>('ComponentGroups', params);
  }
  getById(id: number) {
    return this.api.get<M.ComponentGroup>(`ComponentGroups/${id}`);
  }
  create(payload: M.CreateComponentGroupRequest) {
    return this.api.post<M.ComponentGroup>('ComponentGroups', payload);
  }
  createRange(payload: M.CreateComponentGroupRequest[]) {
    return this.api.post<M.ComponentGroup[]>('ComponentGroups/batch', payload);
  }
  update(id: number, payload: M.UpdateComponentGroupRequest) {
    return this.api.put<void>(`ComponentGroups/${id}`, payload);
  }
  reorder(id: number, newOrder: number) {
    return this.api.put<void>(`ComponentGroups/${id}/reorder`, { newOrder });
  }
  remove(id: number) {
    return this.api.delete<void>(`ComponentGroups/${id}`);
  }

  getSyncPreview(componentTypeId: number) {
    return this.api.get<M.SyncComponentGroupPreview>('ComponentGroups/sync-preview', {
      componentTypeId,
    });
  }
  sync(payload: M.SyncComponentGroupRequest) {
    return this.api.post<M.SyncComponentGroupResult>('ComponentGroups/sync', payload);
  }
  syncSelectedGroups(payload: M.SyncSelectedGroupsRequest) {
    return this.api.post<M.SyncComponentGroupResult>(
      'ComponentGroups/sync-selected-groups',
      payload,
    );
  }

  getCopyPreview(targetMajorId: number) {
    return this.api.get<M.StructureCopyPreview>('ComponentGroups/copy-preview', { targetMajorId });
  }
  copyStructure(
    sourceMajorId: number,
    targetMajorId: number,
    groupTypeId: number,
    componentTypeId?: number | null,
  ) {
    return this.api.post<M.CopyStructureResult>('ComponentGroups/copy-structure', {
      sourceMajorId,
      targetMajorId,
      groupTypeId,
      componentTypeId: componentTypeId ?? null,
    });
  }
}

@Injectable({ providedIn: 'root' })
export class ComponentCourseApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.ComponentCourseQueryParams) {
    return this.api.get<M.PagedResult<M.ComponentCourse>>('ComponentCourses', params);
  }
  create(payload: M.CreateComponentCourseRequest) {
    return this.api.post<M.ComponentCourse>('ComponentCourses', payload);
  }
  remove(componentGroupId: number, courseId: number) {
    return this.api.delete<void>(`ComponentCourses/${componentGroupId}/${courseId}`);
  }
}
