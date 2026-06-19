/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{js,ts,jsx,tsx}'],
  theme: {
    extend: {
      colors: {
        // Surfaces
        'hl-bg':           'var(--hl-bg)',
        'hl-surface':      'var(--hl-surface)',
        'hl-inset':        'var(--hl-inset)',
        'hl-raised':       'var(--hl-raised)',
        // Borders
        'hl-border':       'var(--hl-border)',
        'hl-border-mid':   'var(--hl-border-mid)',
        // Text
        'hl-text':         'var(--hl-text)',
        'hl-text-2':       'var(--hl-text-2)',
        'hl-text-3':       'var(--hl-text-3)',
        'hl-muted':        'var(--hl-muted)',
        'hl-subtle':       'var(--hl-subtle)',
        'hl-icon':         'var(--hl-icon)',
        // Gold
        'hl-gold':         'var(--hl-gold)',
        'hl-gold-light':   'var(--hl-gold-light)',
        'hl-gold-mid':     'var(--hl-gold-mid)',
        'hl-gold-bg':      'var(--hl-gold-bg)',
        'hl-gold-border':  'var(--hl-gold-border)',
        // Red
        'hl-red':          'var(--hl-red)',
        'hl-red-bg':       'var(--hl-red-bg)',
        'hl-red-border':   'var(--hl-red-border)',
        // Accents
        'hl-blue':         'var(--hl-blue)',
        // Observer
        'hl-observer-bg':     'var(--hl-observer-bg)',
        'hl-observer-text':   'var(--hl-observer-text)',
        'hl-observer-border': 'var(--hl-observer-border)',
        // Entity card
        'hl-entity-bg':     'var(--hl-entity-bg)',
        'hl-entity-border': 'var(--hl-entity-border)',
        'hl-entity-hidden': 'var(--hl-entity-hidden)',
        // Discord
        'hl-discord':       'var(--hl-discord)',
        'hl-discord-hover': 'var(--hl-discord-hover)',
      },
    },
  },
  plugins: [],
}
