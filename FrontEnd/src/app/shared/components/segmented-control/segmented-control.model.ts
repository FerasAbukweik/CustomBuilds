export interface SegmentedOption<Value extends string | number = string> {
  readonly id: Value;
  readonly label: string;
  readonly icon?: { readonly path: string; readonly filled?: boolean };
  readonly route?: string;
}
