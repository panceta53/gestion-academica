import { HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { fakeListLayout, render, restoreListLayout, typeInto } from '../../../../testing';
import { injectRemoteSource, SelectOption } from '../../../core/options/remote-source';
import { RemoteSelect } from './remote-select';

const URL = '/api/estudiantes';
const ITEM_HEIGHT = 44;

@Component({
  imports: [RemoteSelect],
  template: `<app-remote-select
    [source]="source"
    ariaLabel="Student"
    (chosen)="chosen.set($event)"
  />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class Host {
  readonly source = injectRemoteSource(URL);
  readonly chosen = signal<SelectOption | null>(null);
}

const student = (number: number) => ({ id: number, nombre: `Student ${number}` });
const pageOf = (from: number, to: number, total: number) => ({
  items: Array.from({ length: to - from + 1 }, (_, index) => student(from + index)),
  totalRegistros: total,
});

async function open() {
  const view = await render(Host);
  const http = TestBed.inject(HttpTestingController);
  /** Lets the timers of PrimeNG run before looking at the page again. */
  const tick = async () => {
    await new Promise((resolve) => setTimeout(resolve, 20));
    view.fixture.detectChanges();
  };
  const next = () => vi.waitFor(() => http.expectOne((request) => request.url === URL));
  const answer = async (request: TestRequest, body: object, status = 200) => {
    request.flush(body, { status, statusText: status === 200 ? 'OK' : 'Error' });
    await tick();
  };
  const names = () =>
    Array.from(document.querySelectorAll('.p-autocomplete-option'), (option) =>
      option.textContent!.trim(),
    );
  const scrollTo = async (index: number) => {
    const list = document.querySelector<HTMLElement>('.p-virtualscroller')!;
    Object.defineProperty(list, 'scrollTop', { configurable: true, value: index * ITEM_HEIGHT });
    list.dispatchEvent(new Event('scroll'));
    await tick();
  };
  const noRequest = () => http.expectNone((request) => request.url === URL);
  /** Answers the first page and waits for the list, which measures itself on a timer. */
  const show = async (body: object) => {
    await answer(first, body);
    await vi.waitFor(async () => {
      await tick();
      expect(names().length).toBeGreaterThan(0);
    });
  };
  const input = view.page.querySelector('input')!;

  view.page.querySelector<HTMLButtonElement>('button.p-autocomplete-dropdown')!.click();
  const first = await next();
  return { ...view, http, tick, next, answer, names, scrollTo, noRequest, input, first, show };
}

describe('remote select', () => {
  beforeEach(() => {
    fakeListLayout();
    vi.stubGlobal('matchMedia', () => ({
      matches: false,
      addListener: () => undefined,
      removeListener: () => undefined,
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
    }));
  });
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify({ ignoreCancelled: true });
    document.querySelectorAll('.p-autocomplete-overlay').forEach((overlay) => overlay.remove());
  });
  afterAll(() => {
    restoreListLayout();
    vi.unstubAllGlobals();
  });

  it('asks for the next page only when scrolled near the end, and appends it', async () => {
    const select = await open();
    expect(select.first.request.params.get('pagina')).toBe('1');
    expect(select.first.request.params.get('tamanioPagina')).toBe('25');
    await select.show(pageOf(1, 25, 30));
    await select.scrollTo(5);
    select.noRequest();

    await select.scrollTo(20);
    const second = await select.next();
    expect(second.request.params.get('pagina')).toBe('2');
    await select.answer(second, pageOf(26, 30, 30));

    await select.scrollTo(25);
    expect(select.names()).toContain('Student 30');
    expect(select.names()).toContain('Student 25');
  });

  it('asks for a page once, and for none when every choice is loaded', async () => {
    const select = await open();
    await select.show(pageOf(1, 25, 30));

    await select.scrollTo(20);
    const second = await select.next();
    await select.scrollTo(18);
    await select.scrollTo(21);
    select.noRequest();
    await select.answer(second, pageOf(26, 30, 30));

    await select.scrollTo(25);
    await select.scrollTo(20);
    await select.scrollTo(25);
    select.noRequest();
  });

  it('a new text starts at the first page and drops the late page of the previous one', async () => {
    const select = await open();
    await select.show(pageOf(1, 25, 60));
    await select.scrollTo(20);
    const late = await select.next();

    typeInto(select.input, 'Student 4');
    const search = await select.next();

    expect(late.cancelled).toBe(true);
    expect(search.request.params.get('pagina')).toBe('1');
    expect(search.request.params.get('busqueda')).toBe('Student 4');
    await select.answer(search, pageOf(40, 49, 10));
    await select.scrollTo(0);
    expect(select.names()[0]).toBe('Student 40');
    expect(select.names()).not.toContain('Student 1');
  });

  it('shows the results of a new text from the top', async () => {
    const select = await open();
    await select.show(pageOf(1, 25, 30));
    await select.scrollTo(20);
    await select.answer(await select.next(), pageOf(26, 30, 30));
    // Unlike the stub of the fake layout, this one moves the list, as a browser does.
    Element.prototype.scrollTo = function (this: Element, options?: ScrollToOptions | number) {
      const { top } = options as ScrollToOptions;
      Object.defineProperty(this, 'scrollTop', { configurable: true, value: top });
      this.dispatchEvent(new Event('scroll'));
    } as Element['scrollTo'];

    typeInto(select.input, 'Student');
    await select.answer(await select.next(), pageOf(1, 25, 30));

    expect(document.querySelector('.p-virtualscroller')!.scrollTop).toBe(0);
    expect(select.names()[0]).toBe('Student 1');
  });

  it('asks for a failed first page only once', async () => {
    const select = await open();
    // The scroller reports the empty list again when the failure reaches it.
    await select.answer(select.first, {}, 500);
    for (let frame = 0; frame < 3; frame++) await select.tick();

    select.noRequest();
  });

  it('keeps what is loaded when a later page fails, and asks for it again', async () => {
    const select = await open();
    await select.show(pageOf(1, 25, 30));
    await select.scrollTo(20);
    await select.answer(await select.next(), {}, 500);

    await select.scrollTo(10);
    expect(select.names()).toContain('Student 11');

    await select.scrollTo(20);
    const again = await select.next();
    expect(again.request.params.get('pagina')).toBe('2');
    await select.answer(again, pageOf(26, 30, 30));
  });

  it('marks its panel, which is given a width of its own to show long names', async () => {
    const select = await open();
    await select.show(pageOf(1, 25, 30));

    const panel = document.querySelector<HTMLElement>('.p-autocomplete-overlay')!;
    // jsdom has no layout: the width itself is checked in a browser.
    expect(panel.classList).toContain('remote-select-panel');
  });

  it('picks a choice of a later page', async () => {
    const select = await open();
    await select.show(pageOf(1, 25, 30));
    await select.scrollTo(20);
    await select.answer(await select.next(), pageOf(26, 30, 30));
    await select.scrollTo(25);

    Array.from(document.querySelectorAll<HTMLElement>('.p-autocomplete-option'))
      .find((option) => option.textContent!.trim() === 'Student 30')!
      .click();
    await select.tick();

    expect(select.fixture.componentInstance.chosen()).toEqual({ value: 30, label: 'Student 30' });
    expect(select.input.value).toBe('Student 30');
  });
});
