// The keyboard of the file preview when a page in its frame has the focus: node --test tests/js/*.test.mjs
import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { trapFocus, releaseFocus } from '../../src/Klyroo.Display/wwwroot/klyroo-display-media.js';

// The window of the page shown in the frame. Node has EventTarget and Event, not KeyboardEvent.
globalThis.KeyboardEvent = class extends Event {
  constructor(type, { key, code, ...init } = {}) {
    super(type, init);
    this.key = key;
    this.code = code;
  }
};
globalThis.HTMLIFrameElement = class {
  constructor(contentWindow) { this.contentWindow = contentWindow; }
};
globalThis.document = Object.assign(new EventTarget(), { body: {}, activeElement: null });

class FakeDialog extends EventTarget {
  isConnected = true;
  frames = [];
  keys = [];
  constructor() {
    super();
    this.addEventListener('keydown', (event) => this.keys.push(event.key));
  }
  contains() { return false; }
  querySelectorAll(selector) { return selector === 'iframe' ? this.frames : []; }
  /** The frame ended loading a page. The event is captured on the dialog, with the frame as its target. */
  load(frame) {
    const event = new Event('load');
    Object.defineProperty(event, 'target', { value: frame });
    this.dispatchEvent(event);
  }
}

const press = (window, key) => {
  window.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
};

let dialog;
beforeEach(() => {
  releaseFocus(false);
  dialog = new FakeDialog();
});

test('Escape pressed in a page that loads after the opening reaches the dialog', () => {
  trapFocus(dialog);
  const page = new EventTarget();
  dialog.load(new HTMLIFrameElement(page));
  press(page, 'Escape');
  assert.deepEqual(dialog.keys, ['Escape']);
});

test('Escape reaches the dialog once when the page was there before the trap and loads again', () => {
  const page = new EventTarget();
  const frame = new HTMLIFrameElement(page);
  dialog.frames.push(frame);
  trapFocus(dialog);
  press(page, 'Escape');
  dialog.load(frame);
  press(page, 'Escape');
  assert.deepEqual(dialog.keys, ['Escape', 'Escape']);
});

test('The other keys, and an Escape the page uses, stay with the page', () => {
  trapFocus(dialog);
  const page = new EventTarget();
  page.addEventListener('keydown', (event) => { if (event.key === 'Escape') event.preventDefault(); });
  dialog.load(new HTMLIFrameElement(page));
  press(page, 'ArrowRight');
  press(page, 'Home');
  press(page, 'Escape');
  assert.deepEqual(dialog.keys, []);
});

test('A frame of another origin and an element that is not a frame are left alone', () => {
  trapFocus(dialog);
  dialog.load(new HTMLIFrameElement({ get addEventListener() { throw new Error('SecurityError'); } }));
  dialog.load(new HTMLIFrameElement(null));
  dialog.load({ contentWindow: { addEventListener: () => assert.fail('not a frame') } });
});

test('Once the preview is closed, a page that is still there closes nothing', () => {
  trapFocus(dialog);
  const page = new EventTarget();
  const frame = new HTMLIFrameElement(page);
  dialog.load(frame);
  releaseFocus();
  press(page, 'Escape');
  dialog.load(new HTMLIFrameElement({ addEventListener: () => assert.fail('still listening') }));
  assert.deepEqual(dialog.keys, []);
});
