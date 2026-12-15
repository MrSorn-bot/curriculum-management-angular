import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';

import { AuthStore } from '../../core/auth/auth.store';
import { formatThaiDate, roleLabel } from '../../core/utils/labels';
import { Avatar } from '../../shared/ui/avatar';
import { BackButton } from '../../shared/ui/back-button';
import { Icon } from '../../shared/ui/icon';
import { ProfileEditDialog } from './profile-edit-dialog';

@Component({
  selector: 'app-profile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Avatar, BackButton, Icon, ProfileEditDialog],
  templateUrl: './profile.html',
})
export class Profile {
  protected readonly auth = inject(AuthStore);

  protected readonly roleText = computed(() => this.auth.roles().map(roleLabel).join(', ') || '-');
  protected readonly createdAt = computed(() => formatThaiDate(this.auth.user()?.createdAt));
  protected readonly editOpen = signal(false);
}
