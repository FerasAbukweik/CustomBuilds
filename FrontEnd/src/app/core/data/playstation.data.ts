import { ControllerType } from '../models/controller-type';
import type { BuildPart } from '../models/build-part.types';
import type { PlatformData } from '../models/platform-data.types';

const assetRoot = 'assets/aim-dualsense';

const aimDualsenseParts: BuildPart[] = [
  { name: 'Front shell', previewView: 'top', options: [] },
  { name: 'Center trim', previewView: 'top', options: [] },
  { name: 'Action buttons', previewView: 'top', options: [] },
  { name: 'D-pad', previewView: 'top', options: [] },
  { name: 'Share / Options', previewView: 'top', options: [] },
  { name: 'Digital Buttons', previewView: 'top', options: [] },
  { name: 'Thumbstick base', previewView: 'top', options: [] },
  { name: 'Left thumbstick', previewView: 'top', options: [] },
  { name: 'Right thumbstick', previewView: 'top', options: [] },
  { name: 'Rings', previewView: 'top', options: [] },
  { name: 'Touchpad', previewView: 'top', options: [] },
  { name: 'Rear paddles', previewView: 'bottom', options: [] },
  { name: 'Rear grips', previewView: 'bottom', options: [] },
  { name: 'Smart Bumpers', previewView: 'bottom', options: [] },
];

const frontOrder = aimDualsenseParts.map((_, index) => index);
// The rear grip covers the casing, so the paddle overlay must be above it.
const rearOrder = [...frontOrder.slice(0, 11), 12, 11, 13];

const aimDualsensePreview = {
  model: 'Custom Aim DualSense Controller',
  studio: 'DualSense Studio',
  credit: 'AimControllers',
  source: 'https://eu.aimcontrollers.com/customize-ps5-controller/',
  viewNames: { top: 'Front', bottom: 'Rear' },
  ratio: { top: '1016 / 714', bottom: '1016 / 714' },
  base: {
    top: `${assetRoot}/layer-46ec4904d2bc-ps-button.webp`,
    bottom: `${assetRoot}/layer-74a36630f4b3.webp`,
  },
  order: { top: frontOrder, bottom: rearOrder },
  thumbnail: `${assetRoot}/default-preview.webp`,
};

export const playstationData: PlatformData = {
  type: ControllerType.PS5,
  id: ControllerType.PS5,
  label: 'PlayStation',
  family: 'PS5',
  name: 'PlayStation',
  description: 'Customize a DualSense controller for PS5 and explore controller accessories.',
  compatibility: 'For the standard PS5 DualSense controller.',
  finish: 'White shell · Graphite controls',
  media: {
    editorial:
      'https://res.cloudinary.com/ql2qkgn5/image/upload/v1796484396/custombuilds/site/dualsense-checkout.webp',
    video: 'assets/dualsense-ps5.mp4',
    poster:
      'https://res.cloudinary.com/ql2qkgn5/image/upload/v1796484396/custombuilds/site/dualsense-ps5-poster.webp',
    front:
      'https://res.cloudinary.com/ql2qkgn5/image/upload/v1796484395/custombuilds/site/dualsense-front.webp',
    frontHeight: 464,
    rear: 'https://res.cloudinary.com/ql2qkgn5/image/upload/v1796484397/custombuilds/site/dualsense-trigger-photo.webp',
    rearHeight: 330,
    rearCredit: {
      author: 'Chris Woodrich',
      source:
        'https://commons.wikimedia.org/wiki/File:Playstation_5_DualSense_controller_in_Midnight_Black,_2026-02-07_(rear).jpg',
      license: 'CC BY-SA 4.0',
      licenseUrl: 'https://creativecommons.org/licenses/by-sa/4.0/',
    },
  },
  parts: aimDualsenseParts,
  imagePreview: aimDualsensePreview,
  storage: { draft: 'cb.dualsense.aim.draft' },
};
