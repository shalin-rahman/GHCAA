import { expect as baseExpect, test as base, type Page, type PageAssertionsToHaveScreenshotOptions } from '@playwright/test';

export type { Page } from '@playwright/test';

// Text edges vary between browser processes, by up to 62 and 448 pixels at these two thresholds.
// The first check catches text that moved by a pixel, the second catches a changed text colour.
const LIMITS = [
  { threshold: 0.35, maxDiffPixels: 75 },
  { threshold: 0.25, maxDiffPixels: 600 },
];

export const expect = baseExpect.extend({
  async toHaveScreenshot(page: Page, name: string, options: PageAssertionsToHaveScreenshotOptions = {}) {
    for (const limit of LIMITS) {
      await baseExpect(page).toHaveScreenshot(name, { ...limit, ...options });
    }
    return { pass: true, message: () => `${name} matches its baseline` };
  },
});

// The baselines hold today's date, event states and the footer year, so every run uses this moment.
const FIXED_TIME = new Date('2027-01-01T12:00:00+06:00');

export const test = base.extend({
  // Text edges differ between runs with the default font smoothing and parallel drawing.
  launchOptions: [{
    args: [
      '--disable-lcd-text',
      '--font-render-hinting=none',
      '--disable-partial-raster',
      '--disable-skia-runtime-opts',
      '--num-raster-threads=1',
      '--force-color-profile=srgb',
    ],
  }, { scope: 'worker' }],
  timezoneId: 'Asia/Dhaka',
  page: async ({ page }, use) => {
    await page.clock.setFixedTime(FIXED_TIME);
    await use(page);
  },
});
