import { Injectable, inject } from '@angular/core';

import * as M from '../models';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class CourseApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.CourseQueryParams) {
    return this.api.get<M.PagedResult<M.Course>>('Courses', params);
  }
  getById(id: number) {
    return this.api.get<M.Course>(`Courses/${id}`);
  }
  create(payload: M.CreateCourseRequest) {
    return this.api.post<M.Course>('Courses', payload);
  }
  update(id: number, payload: M.UpdateCourseRequest) {
    return this.api.put<void>(`Courses/${id}`, payload);
  }
  remove(id: number) {
    return this.api.delete<void>(`Courses/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class CourseCodeRequestApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.CourseCodeRequestQueryParams) {
    return this.api.get<M.PagedResult<M.CourseCodeRequest>>('CourseCodeRequests', params);
  }
  getById(id: number) {
    return this.api.get<M.CourseCodeRequest>(`CourseCodeRequests/${id}`);
  }
  create(payload: M.CreateCourseCodeRequestRequest) {
    return this.api.post<M.CourseCodeRequest>('CourseCodeRequests', payload);
  }
  update(id: number, payload: M.UpdateCourseCodeRequestRequest) {
    return this.api.put<M.CourseCodeRequest>(`CourseCodeRequests/${id}`, payload);
  }
  remove(id: number) {
    return this.api.delete<void>(`CourseCodeRequests/${id}`);
  }
  getCurriculumUsages(courseId?: number | null) {
    return this.api.get<M.CourseCurriculumUsage[]>('CourseCodeRequests/curriculum-usages', {
      courseId,
    });
  }
}

@Injectable({ providedIn: 'root' })
export class SimilarityCheckApi {
  private readonly api = inject(ApiClient);

  checkCourses(payload: M.CourseSimilarityCheckRequest) {
    return this.api.post<M.SimilarityCheckResult[]>('similarity-check/courses', payload);
  }
  checkCurriculums(payload: M.CurriculumSimilarityCheckRequest) {
    return this.api.post<M.SimilarityCheckResult[]>('similarity-check/curriculums', payload);
  }
  checkMajors(payload: M.MajorSimilarityCheckRequest) {
    return this.api.post<M.SimilarityCheckResult[]>('similarity-check/majors', payload);
  }
}
