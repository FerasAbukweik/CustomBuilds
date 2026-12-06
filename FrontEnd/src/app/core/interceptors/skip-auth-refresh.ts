import { HttpContextToken } from '@angular/common/http';

export const skipAuthRefresh = new HttpContextToken(() => false);
