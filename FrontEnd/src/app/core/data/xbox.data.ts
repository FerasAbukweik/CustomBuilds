import { ControllerType } from '../models/controller-type';
import type { BuildPart } from '../models/build-part.types';
import type { PlatformData } from '../models/platform-data.types';

const assetRoot = 'assets/aim-xbox';

const aimXboxParts: BuildPart[] = [
  { name: 'Front shell', previewView: 'top', options: [] },
  { name: 'Action buttons', previewView: 'top', options: [] },
  { name: 'D-pad', previewView: 'top', options: [] },
  { name: 'Share / Options', previewView: 'top', options: [] },
  { name: 'Triggers & bumpers', previewView: 'bottom', options: [] },
  {
    name: 'Left thumbstick base',
    previewView: 'top',
    options: [],
    availableWhen: { part: 'Left thumbstick', selection: 'custom', keepDefaultLayer: true },
  },
  {
    name: 'Right thumbstick base',
    previewView: 'top',
    options: [],
    availableWhen: { part: 'Right thumbstick', selection: 'custom', keepDefaultLayer: true },
  },
  { name: 'Left thumbstick', previewView: 'top', options: [] },
  { name: 'Right thumbstick', previewView: 'top', options: [] },
  { name: 'TMR sensors', previewView: 'top', options: [] },
  { name: 'Rear grips', previewView: 'bottom', options: [] },
  { name: 'Rear paddles', previewView: 'bottom', options: [] },
  {
    name: 'Upper left paddle',
    previewView: 'bottom',
    options: [],
    availableWhen: { part: 'Rear paddles', selection: 1 },
  },
  {
    name: 'Lower left paddle',
    previewView: 'bottom',
    options: [],
    availableWhen: { part: 'Rear paddles', selection: 1 },
  },
  {
    name: 'Upper right paddle',
    previewView: 'bottom',
    options: [],
    availableWhen: { part: 'Rear paddles', selection: 1 },
  },
  {
    name: 'Lower right paddle',
    previewView: 'bottom',
    options: [],
    availableWhen: { part: 'Rear paddles', selection: 1 },
  },
  { name: 'Smart triggers', previewView: 'bottom', options: [] },
  { name: 'Vibration motors', previewView: 'top', options: [] },
];

const layerOrder = aimXboxParts.map((_, index) => index);

const aimXboxPreview: PlatformData['imagePreview'] = {
  model: 'Custom Aim Xbox Controller',
  studio: 'Xbox Controller Studio',
  credit: 'AimControllers',
  source: 'https://eu.aimcontrollers.com/customize-xbox-controller/',
  viewNames: { top: 'Front', bottom: 'Rear' },
  ratio: { top: '813 / 571', bottom: '813 / 571' },
  base: {
    top: `${assetRoot}/layer-16368b15c1b7-studio-v3.webp`,
    bottom: `${assetRoot}/layer-462ed5574ac3-studio.webp`,
  },
  order: { top: layerOrder, bottom: layerOrder },
  thumbnail: `${assetRoot}/default-white-bumpers-preview-v2.webp`,
};

export const xboxData: PlatformData = {
  type: ControllerType.Xbox,
  id: ControllerType.Xbox,
  label: 'Xbox',
  family: 'Xbox',
  name: 'Xbox',
  description: 'Customize a Hazard 117 controller for Xbox and explore controller accessories.',
  compatibility: 'For the Xbox Hazard 117 controller.',
  finish: 'White shell · Hazard Orange triggers',
  media: {
    editorial:
      'https://res.cloudinary.com/ql2qkgn5/image/upload/v1796484428/custombuilds/site/xbox-studio-still.webp',
    video: 'assets/elite-series-2.mp4',
    poster:
      'https://res.cloudinary.com/ql2qkgn5/image/upload/v1796484397/custombuilds/site/elite-series-2-poster.webp',
    front:
      'https://res.cloudinary.com/ql2qkgn5/image/upload/v1796484397/custombuilds/site/hazard-front.webp',
    frontHeight: 462,
    rear: 'https://res.cloudinary.com/ql2qkgn5/image/upload/v1796484428/custombuilds/site/xbox-trigger-photo.webp',
    rearHeight: 330,
    rearCredit: {
      author: 'mliu92',
      source:
        'https://commons.wikimedia.org/wiki/File:Xbox_One_Elite_Wireless_Controller_Series_2_(Model_1797)_-_underside.jpg',
      license: 'CC BY-SA 2.0',
      licenseUrl: 'https://creativecommons.org/licenses/by-sa/2.0/',
    },
  },
  parts: aimXboxParts,
  imagePreview: aimXboxPreview,
  storage: { draft: 'cb.xbox.aim.draft' },
};
