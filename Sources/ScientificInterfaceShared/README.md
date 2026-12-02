# Eii.Ecopath.ScientificInterfaceShared

Foundation library with Ecopath with Ecosim Scientific User Interface elements

https://ecopath.org/

## Grid CSV files

Grid CSV import and export use the delimiter and decimal point configured under **Tools > Options > CSV Files**.
Initially these come from the computer's regional list and decimal separators; **Set defaults** restores those regional
values. Import uses the configured delimiter rather than detecting it, so choose the file's format before importing.
Fields are quoted when needed, including when a value contains the delimiter. Grid files exported from the application
use UTF-8 with a byte order mark (BOM) to improve Excel compatibility. Some older CSV readers may show the BOM as part of
the first field.

Visible rows and columns are exported, including headers and read-only cells; hidden rows and columns are omitted.
Floating-point values use round-trip precision without grouping separators. Null-styled cells are exported as empty fields.
The file must have the same visible row and column counts as the grid; fixed header text must match. Only editable cells
are updated. Imported numbers must use the configured decimal point and no grouping separators. Empty numeric fields are
interpreted as the model's null value.

The importer validates the layout and editable values before applying them. A validation failure leaves the grid
unchanged, but a failure while applying values can leave partial changes; check the grid when warned. Other EwE CSV
features may use separate settings and formats.
