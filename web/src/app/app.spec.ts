import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import en from '../../public/i18n/en.json';
import { App } from './app';
import { translocoTesting } from './core/i18n/transloco-testing';

describe('App', () => {
  it('renders the product name from en.json', async () => {
    TestBed.configureTestingModule({
      imports: [App, ...translocoTesting.imports],
      providers: [provideRouter([]), ...translocoTesting.providers],
    });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    const heading = (fixture.nativeElement as HTMLElement).querySelector('h1');
    expect(heading?.textContent).toBe(en.app.name);
  });
});
