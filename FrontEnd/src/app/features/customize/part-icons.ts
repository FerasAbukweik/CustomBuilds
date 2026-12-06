const shell =
  'M7 5h10a3 3 0 0 1 3 2.4l1.7 8.5a2.5 2.5 0 0 1-4.2 2.3L15 16H9l-2.5 2.2a2.5 2.5 0 0 1-4.2-2.3L4 7.4A3 3 0 0 1 7 5Z';
const leftPaddle = 'M6 5h5v8l-3 5H5v-4z';
const rightPaddle = 'M18 5h-5v8l3 5h3v-4z';

const partIcons: Readonly<Record<string, string>> = {
  'Front shell': shell + 'M8 8h8',
  'Center trim': 'M4 5h4l2 4h4l2-4h4v6l-4 6H8l-4-6z',
  'Action buttons':
    'M12 2.5a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5Zm-7 7a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5Zm14 0a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5Zm-7 7a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5Z',
  'D-pad': 'M9 3h6v6h6v6h-6v6H9v-6H3V9h6z',
  'Share / Options': 'M3 10h7v6H3zM14 8h7m-7 4h7m-7 4h7M6.5 10V4m-2 2 2-2 2 2',
  'Digital Buttons': 'M13 2 5 13h6l-1 9 9-12h-6z',
  'Thumbstick base': 'M5 8c0-2 3-4 7-4s7 2 7 4-3 4-7 4-7-2-7-4Zm0 0v6c0 2 3 4 7 4s7-2 7-4V8m-7-1v2',
  'Left thumbstick base':
    'M3 8c0-2 2-3 5-3s5 1 5 3-2 3-5 3-5-1-5-3Zm0 0v5c0 2 2 3 5 3s5-1 5-3V8m4 0h4m-2 0v8',
  'Right thumbstick base':
    'M11 8c0-2 2-3 5-3s5 1 5 3-2 3-5 3-5-1-5-3Zm0 0v5c0 2 2 3 5 3s5-1 5-3V8M3 8h4m-2 0v8',
  'Left thumbstick': 'M8 4a6 6 0 1 0 0 12A6 6 0 0 0 8 4Zm0 4v4m0 4v3m-3 0h6m6-11v8h5',
  'Right thumbstick':
    'M16 4a6 6 0 1 0 0 12 6 6 0 0 0 0-12Zm0 4v4m0 4v3m-3 0h6M2 16V8h3a2 2 0 0 1 0 4H2m3 0 2 4',
  Rings: 'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18Zm0 5a4 4 0 1 0 0 8 4 4 0 0 0 0-8Z',
  Touchpad: 'M5 5h14l2 9H3zm4 13h6M8 9h.01m4 0h.01m4 0h.01',
  'Rear paddles': leftPaddle + rightPaddle,
  'Upper left paddle': leftPaddle + 'M16 5h4m-2-2v4',
  'Lower left paddle': leftPaddle + 'M16 17h4m-2-2v4',
  'Upper right paddle': rightPaddle + 'M4 5h4M6 3v4',
  'Lower right paddle': rightPaddle + 'M4 17h4m-2-2v4',
  'Rear grips': 'M3 8l5-4 2 6-4 9H3zm18 0-5-4-2 6 4 9h3zM5 11l2-2m-2 6 2-2m10-4 2 2m-2 2 2 2',
  'Smart Bumpers': 'M3 10V6h18v4h-6m-6 0H3m9-2-2 5h4l-2 4',
  'Triggers & bumpers': 'M3 5h18v4H3zm3 4v5l3 5h3v-5m6-5v5l-3 5h-3',
  'Smart triggers': 'M5 4h14v5h-5l-3 10H7l2-10H5z',
  'TMR sensors':
    'M7 7h10v10H7zM10 3v4m4-4v4m-4 10v4m4-4v4M3 10h4m-4 4h4m10-4h4m-4 4h4m-9-3 2 2-2 2-2-2z',
  'Vibration motors':
    'M8 8h8v8H8zM5 7a8 8 0 0 0 0 10m14-10a8 8 0 0 1 0 10M2 5a12 12 0 0 0 0 14M22 5a12 12 0 0 1 0 14',
};

export function partIcon(name: string): string {
  return partIcons[name] ?? shell;
}
