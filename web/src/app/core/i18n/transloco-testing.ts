import {
  TranslocoMissingHandler,
  TranslocoTestingModule,
  provideTranslocoMissingHandler,
} from '@jsverse/transloco';
import en from '../../../../public/i18n/en.json';

class ThrowingMissingHandler implements TranslocoMissingHandler {
  handle(key: string): never {
    throw new Error(`Missing translation key: ${key}`);
  }
}

/** Test setup that loads the real en.json and fails on a missing key. */
export const translocoTesting = {
  imports: [
    TranslocoTestingModule.forRoot({
      langs: { en },
      translocoConfig: { availableLangs: ['en'], defaultLang: 'en' },
      preloadLangs: true,
    }),
  ],
  providers: [provideTranslocoMissingHandler(ThrowingMissingHandler)],
};
