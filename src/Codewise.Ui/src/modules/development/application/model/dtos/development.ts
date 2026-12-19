/** One stored placeholder value of a component, without its content. */
export interface ComponentPlaceholderValueDto {
  id: string;
  sha256: string;
}

/** Full component read model (`GET /api/components/{m}/{l}/{t}/{c}`). */
export interface ComponentDetailsDto {
  moduleId: string;
  moduleName: string;
  layerId: string;
  layerName: string;
  componentTypeId: string;
  componentTypeName: string;
  componentId: string;
  name: string;
  boundaryId: string;
  boundaryName: string;
  boundaryTargetId: string;
  sourcePath: string | null;
  sourceSha256: string | null;
  placeholderValues: ComponentPlaceholderValueDto[];
}

/** One placeholder value asset (`GET/PUT /api/placeholder-values/{m}/{c}/{p}`). */
export interface PlaceholderValueDto {
  placeholderId: string;
  content: string | null;
  sha256: string | null;
}
