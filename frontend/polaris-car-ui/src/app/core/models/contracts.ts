export const CarStatusValues = ["Draft","Open","Containment","RootCauseAnalysis","CorrectiveAction","Verification","Closed","Cancelled"] as const;
export type CarStatus = typeof CarStatusValues[number];

export const CarSeverityValues = ["Low","Medium","High","Critical"] as const;
export type CarSeverity = typeof CarSeverityValues[number];

export const CarSourceValues = ["InternalAudit","CustomerComplaint","ProductionNonconformance","Supplier"] as const;
export type CarSource = typeof CarSourceValues[number];

export const NotificationTypeValues = ["Email","Teams"] as const;
export type NotificationType = typeof NotificationTypeValues[number];

export const NotificationStatusValues = ["Pending","Processing","Sent","Failed"] as const;
export type NotificationStatus = typeof NotificationStatusValues[number];

export interface LoginRequest {
  usernameOrEmail: string;
  password: string;
}

export interface LoginResponse {
  userId: string;
  displayName: string;
  roles: string[];
}

export interface CreateCarRequest {
  title: string;
  description: string;
  source: CarSource;
  severity: CarSeverity;
  plant: string;
  line?: string | null;
  partNumber?: string | null;
  ownerId?: string | null;
  approverId?: string | null;
  dueDate?: string | null;
}

export interface UpdateCarRequest {
  title: string;
  description: string;
  source: CarSource;
  severity: CarSeverity;
  plant: string;
  line?: string | null;
  partNumber?: string | null;
  ownerId?: string | null;
  approverId?: string | null;
  dueDate?: string | null;
  containmentAction?: string | null;
  rootCause?: string | null;
  correctiveActionPlan?: string | null;
  verificationNotes?: string | null;
  rowVersion: string;
}

export interface CarResponse {
  id: string;
  carNumber: string;
  title: string;
  description: string;
  source: CarSource;
  severity: CarSeverity;
  plant: string;
  line?: string | null;
  partNumber?: string | null;
  status: CarStatus;
  initiatorId: string;
  ownerId?: string | null;
  approverId?: string | null;
  dueDate?: string | null;
  containmentAction?: string | null;
  rootCause?: string | null;
  correctiveActionPlan?: string | null;
  verificationNotes?: string | null;
  cancellationComment?: string | null;
  createdAt: string;
  createdBy: string;
  updatedAt?: string | null;
  updatedBy?: string | null;
  closedAt?: string | null;
  rowVersion: string;
}

export interface CarListResponse {
  id: string;
  carNumber: string;
  title: string;
  severity: CarSeverity;
  status: CarStatus;
  plant: string;
  ownerId?: string | null;
  approverId?: string | null;
  dueDate?: string | null;
  createdAt: string;
}

export interface CarFilterRequest {
  search?: string | null;
  status?: CarStatus | null;
  severity?: CarSeverity | null;
  plant?: string | null;
  ownerId?: string | null;
  dueFrom?: string | null;
  dueTo?: string | null;
  overdue?: boolean | null;
  sortBy?: string;
  descending?: boolean;
  page?: number;
  pageSize?: number;
}

export interface CarTransitionRequest {
  targetStatus: CarStatus;
  rowVersion: string;
  comment?: string | null;
}

export interface AllowedTransitionResponse {
  targetStatus: CarStatus;
  label: string;
  requiresComment: boolean;
}

export interface ReassignCarRequest {
  ownerId: string;
  rowVersion: string;
  comment?: string | null;
}

export interface CarHistoryResponse {
  id: string;
  actorId: string;
  occurredAt: string;
  eventType: string;
  field?: string | null;
  oldValue?: string | null;
  newValue?: string | null;
  comment?: string | null;
}

export interface CarAttachmentResponse {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedBy: string;
  uploadedAt: string;
}

export interface DashboardSummaryResponse {
  total: number;
  active: number;
  closed: number;
  overdue: number;
  bySeverity: Record<CarSeverity, number>;
  byStatus: Record<CarStatus, number>;
  recent: CarListResponse[];
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface CarUserOption { id: string; displayName: string; roles: string[]; }
