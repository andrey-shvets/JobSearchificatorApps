import { AppPage } from './testing/app-page';

describe('Version', () => {
  it.each(['pending', 'failed'] as const)(
    'is not shown when its request is %s',
    async (version) => {
      const page = await AppPage.openWithVersion(version);

      expect(page.headerTexts).toEqual(['Job Reviewer', 'Showing 0 of 0']);
    },
  );
});
