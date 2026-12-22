import starlight from '@astrojs/starlight';
import { defineConfig } from 'astro/config';
import starlightLinksValidator from 'starlight-links-validator';

// GitHub Pages serves this repository at https://kraaven.github.io/MoodyBlues_Package/.
export default defineConfig({
  site: 'https://kraaven.github.io',
  base: '/MoodyBlues_Package',
  // Old addresses. Destinations are written with the base; Astro does not add it to them.
  redirects: {
    '/replays': '/MoodyBlues_Package/browser/viewer/',
    '/sharing': '/MoodyBlues_Package/browser/sharing/',
    '/shortcuts': '/MoodyBlues_Package/browser/shortcuts/',
    '/reference/known-gaps': '/MoodyBlues_Package/limits/',
    '/reference/wire-protocol': '/MoodyBlues_Package/reference/protocol/',
    '/reference/code-layout': '/MoodyBlues_Package/reference/how-it-works/',
  },
  integrations: [
    starlight({
      title: 'MoodyBlues',
      description: 'Record Unity play sessions and replay them in 3D in the browser.',
      logo: { light: './src/assets/mark-light.svg', dark: './src/assets/mark-dark.svg', alt: '' },
      favicon: '/favicon.svg',
      customCss: ['@fontsource-variable/inter', '@fontsource-variable/space-grotesk', './src/styles/theme.css'],
      components: { SocialIcons: './src/components/SocialIcons.astro' },
      social: [{ icon: 'github', label: 'GitHub', href: 'https://github.com/Kraaven/MoodyBlues_Package' }],
      editLink: { baseUrl: 'https://github.com/Kraaven/MoodyBlues_Package/edit/main/Documentation~/' },
      plugins: [starlightLinksValidator()],
      sidebar: [
        { label: 'Start here', items: ['getting-started', 'limits', 'troubleshooting'] },
        {
          label: 'In Unity',
          items: [
            'guides/keys',
            'guides/recording-objects',
            'guides/prefab-library',
            'guides/recording-control',
            'guides/logs',
            'guides/scene-settings',
            'guides/scene-export',
            'guides/runtime-profiler',
            'guides/menu',
            'guides/samples',
          ],
        },
        {
          label: 'In the browser',
          items: [
            'browser/recordings',
            'browser/viewer',
            'browser/windows',
            'browser/timeline',
            'browser/cameras',
            'browser/performance',
            'browser/notes',
            'browser/export-video',
            'browser/sharing',
            'browser/share-settings',
            'browser/shortcuts',
          ],
        },
        {
          label: 'Reference',
          collapsed: true,
          items: [
            'reference/how-it-works',
            'reference/object-hooks',
            'reference/object-ids',
            'reference/runtime',
            'reference/profiler',
            'reference/protocol',
            'reference/encoding',
          ],
        },
      ],
    }),
  ],
});
