/**
 * The specification concept is used at every level of every boundary, so its
 * read model lives in `shared`: no feature owns it and no consumer imports
 * another boundary's application layer to read it.
 */
export interface SpecificationDto {
  key: string;
  content: string | null;
}
