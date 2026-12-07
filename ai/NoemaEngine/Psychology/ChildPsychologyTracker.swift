import Foundation

/// Tracks the child's emotional and behavioral patterns over time.
/// Feeds into event generation and NPC reactions.
/// Designed to create a living, responsive world that feels smarter than phone AI.
struct ParentingLogEntry: Codable {
    let timestamp: Date
    let actionType: ActionType
    let intensity: Float          // 0.0 – 1.0
    let context: String?
    
    enum ActionType: String, Codable {
        case encouragement
        case neglect
        case generosity
        case frustration
        case curiosity
        case discipline
        case play
        case teaching
        case other
    }
}

final class ChildPsychologyTracker {
    private var log: [ParentingLogEntry] = []
    private let maxEntries = 200
    
    func record(_ entry: ParentingLogEntry) {
        log.append(entry)
        if log.count > maxEntries {
            log.removeFirst(log.count - maxEntries)
        }
    }
    
    /// Summarize recent emotional climate for the LLM
    func recentSummary(days: Int = 3) -> String {
        let cutoff = Calendar.current.date(byAdding: .day, value: -days, to: Date()) ?? Date.distantPast
        let recent = log.filter { $0.timestamp >= cutoff }
        
        guard !recent.isEmpty else {
            return "No significant recent interactions recorded."
        }
        
        let counts = Dictionary(grouping: recent, by: { $0.actionType })
            .mapValues { $0.count }
        
        var parts: [String] = []
        for (type, count) in counts.sorted(by: { $0.value > $1.value }) {
            parts.append("\(type.rawValue): \(count)")
        }
        
        return "Recent parenting patterns (last \(days) days): " + parts.joined(separator: ", ")
    }
    
    func exportForPrompt() -> String {
        recentSummary()
    }
    
    /// Quick emotional climate score for faster decisions
    func currentClimate() -> String {
        let summary = recentSummary(days: 2)
        if summary.contains("encouragement") || summary.contains("play") || summary.contains("generosity") {
            return "positive"
        } else if summary.contains("neglect") || summary.contains("frustration") {
            return "needs_attention"
        }
        return "neutral"
    }
}
