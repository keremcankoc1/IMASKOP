package service

import (
	"context"
	"encoding/json"
	"imaskop/internal/model"
	"imaskop/internal/repository"

	"github.com/google/uuid"
)

func recordAudit(ctx context.Context, q repository.Queryer, actorID uuid.UUID, action, entityType, entityID, reason string, metadata any) error {
	var meta []byte
	if metadata != nil {
		var err error
		meta, err = json.Marshal(metadata)
		if err != nil {
			return err
		}
	}

	_, err := q.ExecContext(ctx, "INSERT INTO audit_logs(actor_id, action, entity_type, entity_id, reason, metadata) VALUES($1, $2, $3, $4, NULLIF($5, ''), $6)",
		actorID, action, entityType, entityID, reason, meta)
	if err != nil {
		return err
	}
	return nil
}

func (s *Service) AuditLogs(ctx context.Context, u model.User) ([]json.RawMessage, error) {
	err := Role(u, model.RoleAdmin)
	if err != nil {
		return nil, err
	}

	return repository.Many(ctx, s.Store.DB, "SELECT to_jsonb(a) FROM audit_logs a ORDER BY created_at DESC LIMIT 200")
}
