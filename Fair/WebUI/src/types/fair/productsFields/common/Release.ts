import { Distributive } from "./Distributive"
import { Hardware } from "./Hardware"

export interface Release {
  name: string
  date?: Date
  version: string
  distributives: Distributive[]
  requirements?: {
    software?: string[]
    hardware?: {
      minimal?: Hardware
      recommended?: Hardware
    }
  }
}
