export interface CollectionState<T> {
  loading: boolean;
  data: T[];
  error: string | null;
}
