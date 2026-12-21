import starlight from '@astrojs/starlight';
import { defineConfig } from 'astro/config';
import starlightLinksValidator from 'starlight-links-validator';

// GitHub Pages serves this repository at https://kraaven.github.io/MoodyBlues_Package/.
export default defineConfig({
  site: 'https://kraaven.github.io',
  base: '/MoodyBlues_Package',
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
        { label: 'In Unity', items: ['guides/keys', 'guides/recording-objects', 'guides/recording-control', 'guides/scene-export', 'guides/runtime-profiler'] },
        { label: 'In the browser', items: ['replays', 'sharing', 'shortcuts'] },
        { label: 'Reference', items: ['reference/how-it-works', 'reference/known-gaps', 'reference/wire-protocol', 'reference/code-layout'] },
      ],
    }),
  ],
});
