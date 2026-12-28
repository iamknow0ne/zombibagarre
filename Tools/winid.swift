// Prints the window number of the built game, so that a still of that window alone can be taken.
import CoreGraphics
let l = CGWindowListCopyWindowInfo([.optionAll], kCGNullWindowID) as! [[String: Any]]
for w in l where (w["kCGWindowOwnerName"] as? String ?? "") == "Zombie Bagarre" { let b = w["kCGWindowBounds"] as! [String: Any]; if (b["Height"] as! Double) > 200 { print(w["kCGWindowNumber"]!, b["Width"]!, b["Height"]!) } }
