import CryptoKit
import Foundation

func lockPath(_ id: String) -> String {
  let key = SHA256.hash(data: Data(id.utf8)).map { String(format: "%02x", $0) }.joined()
  return FileManager.default.temporaryDirectory.appendingPathComponent("app-opening-" + key).path
}
