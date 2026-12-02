import { Component } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { CONTACT_EMAIL, VINTED_PROFILE_URL } from '../../core/config/shop.config';

@Component({
  selector: 'app-footer',
  imports: [RouterLink, MatIcon],
  templateUrl: './footer.html',
})
export class Footer {
  protected readonly year = new Date().getFullYear();
  protected readonly vintedUrl = VINTED_PROFILE_URL;
  protected readonly email = CONTACT_EMAIL;

  protected readonly promises = [
    { icon: 'eco', label: '100 % naturel' },
    { icon: 'spa', label: 'Rituels du hammam' },
    { icon: 'workspace_premium', label: 'Savoir-faire artisanal' },
  ];
}
