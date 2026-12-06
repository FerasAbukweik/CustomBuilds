// Resolve the same selections, stacking order and half-stick masks as the live studio.
import { readFile } from 'node:fs/promises';
import ts from '../FrontEnd/node_modules/typescript/lib/typescript.js';

async function loadCatalogModule(name) {
  const url = new URL(name, import.meta.url);
  const source = await readFile(url, 'utf8');
  const { outputText } = ts.transpileModule(source, {
    compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext },
  });

  return import('data:text/javascript;base64,' + Buffer.from(outputText).toString('base64'));
}
const { aimDualsenseParts: parts, aimDualsensePreview: imagePreview } =
  await loadCatalogModule('./aim-dualsense.catalog.ts');
const { buildPreview } = await loadCatalogModule('../FrontEnd/src/app/core/utils/build-preview.ts');
if (process.argv.includes('--xbox-outro')) {
  const { aimXboxParts: parts, aimXboxPreview: imagePreview } =
    await loadCatalogModule('./aim-xbox.catalog.ts');
  const choices = { 'Front shell': 'Colorsplash', 'Action buttons': 'White', 'D-pad': 'White' };
  const selection = parts.map((part) => {
    if (!(part.name in choices)) return 0;

    const index = part.options.findIndex((option) => option.name === choices[part.name]);
    if (index < 0) throw Error('Missing Xbox finish: ' + choices[part.name]);

    return index;
  });
  console.log(JSON.stringify(buildPreview({ parts, imagePreview }, 'top', selection).layers));
  process.exit(0);
}
const graphic = { 'Front shell': 'MW4' };
function stickColor(color) {
  return {
    ...graphic,
    'Thumbstick base': 'Black',
    'Left thumbstick': color + ' High (+6 mm)',
    'Right thumbstick': color + ' High (+6 mm)',
  };
}
const looks = {
  stock: ['top', {}],
  blue: ['top', { 'Front shell': 'Cobalt Blue' }],
  graphic: ['top', graphic],
  white: ['top', stickColor('White')],
  red: ['top', stickColor('Red')],
};
if (process.argv.includes('--commercial')) {
  const shadowGrey = process.argv.includes('--shadow-grey-buttons');
  const color = shadowGrey ? 'Shadow Grey' : 'Yellow';
  const buttons = { ...graphic, 'Action buttons': color };
  if (shadowGrey || process.argv.includes('--yellow-d-pad')) {
    buttons['D-pad'] = color;
  }

  looks.yellowButtons = ['top', buttons];
}
if (process.argv.includes('--designs')) {
  looks.yotei = ['top', { 'Front shell': 'Yotei' }];
}
if (process.argv.includes('--studio-cut')) {
  Object.assign(looks, {
    crimson: ['top', { 'Front shell': 'Crimson Red' }],
    carbon: ['top', { 'Front shell': 'Carbon' }],
    yellowButtons: ['top', { ...graphic, 'Action buttons': 'Yellow' }],
  });
}
const catalog = {};
for (const [name, [view, choices]] of Object.entries(looks)) {
  const selection = parts.map((part) => {
    const finish = part.name === 'Rear paddles' ? 'None' : choices[part.name];
    if (!finish) return 0;

    const index = part.options.findIndex((option) => option.name === finish);
    if (index < 0) throw Error('Missing catalog option: ' + finish);

    return index;
  });
  catalog[name] = buildPreview({ parts, imagePreview }, view, selection).layers;
}
console.log(JSON.stringify(catalog));
