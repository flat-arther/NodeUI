# Architecture and acceptance criteria

A manager owns a layered queue of roots and one active path. A widget has one structural parent, stable logical focus keys and an independent instance identity. Navigation can expose other ordered views of that structure. A search result carries its own ordinal. A reread never simulates leaving and entering a control.

Use events to signal changes and read external predicates on demand on the owning thread. Preview intentional operations before mutation. Committed changes and authoritative removal cannot be vetoed. Batch related changes and repair focus once. Keep equivalent refresh silent and preserve pending navigation speech.

Role, checked state, availability, selection, expansion, description and value are independent. Inline branches participate in traversal. Submenus own a local scope. Specialized controls own their private children. Hosts supply output, localization, keyboard translation, composition, clipboard and logging. No runtime code generation or engine references.

Regression checks exercise mounted widgets through dispatch and recorded output, including cancellation, replacement, result counts, same-focus searches, navigation and teardown. Exercise both framework targets and publish a real native consumer. Track virtualization, selection, editing, async lifetime, live regions and diagnostics alongside ordinary controls.
