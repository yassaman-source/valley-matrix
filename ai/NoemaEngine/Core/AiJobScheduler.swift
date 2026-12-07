import Foundation

/// Priority queue of AI jobs
/// Suggested order:
/// 1. VillageMatrix
/// 2. Child event
/// 3. Dialogue of the NPC nearest the player
/// 4. Everything else
enum AiJobPriority: Int, Comparable {
    case villageMatrix = 0
    case childEvent = 1
    case nearbyNPCDialogue = 2
    case background = 3
    
    static func < (lhs: AiJobPriority, rhs: AiJobPriority) -> Bool {
        lhs.rawValue < rhs.rawValue
    }
}

struct AiJob {
    let id: UUID
    let priority: AiJobPriority
    let estimatedTokens: Int
    let execute: () async throws -> Void
}

final class AiJobScheduler {
    
    private var queue: [AiJob] = []
    private let budget: TokenBudget
    private var isRunning = false
    
    init(budget: TokenBudget) {
        self.budget = budget
    }
    
    func enqueue(_ job: AiJob) {
        queue.append(job)
        queue.sort { $0.priority < $1.priority }
        Task { await processQueue() }
    }
    
    private func processQueue() async {
        guard !isRunning else { return }
        isRunning = true
        
        while !queue.isEmpty {
            let job = queue[0]
            
            guard budget.canAfford(tokens: job.estimatedTokens) else {
                // Not enough budget, wait a little
                try? await Task.sleep(nanoseconds: 500_000_000)
                continue
            }
            
            queue.removeFirst()
            
            do {
                _ = budget.consume(tokens: job.estimatedTokens)
                try await job.execute()
            } catch {
                print("[AiJobScheduler] Job failed: \(error)")
            }
        }
        
        isRunning = false
    }
}
