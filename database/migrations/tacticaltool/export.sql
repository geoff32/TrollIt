SELECT jsonb_pretty(
    jsonb_build_object(
        'format', 'tacticaltool-export-v1',
        'exportedAt', now() AT TIME ZONE 'utc',
        'users',
        COALESCE(
            (
                SELECT jsonb_agg(
                    jsonb_build_object(
                        'trollNumber', trollaccount.trollid::text,
                        'restrictedPassword', trollaccount.scripttoken
                    )
                    ORDER BY trollaccount.trollid
                )
                FROM app.trollaccounts AS trollaccount
            ),
            '[]'::jsonb
        ),
        'groups',
        COALESCE(
            (
                SELECT jsonb_agg(
                    jsonb_build_object(
                        'id', policy.id::text,
                        'name', policy.name,
                        'members',
                        COALESCE(
                            (
                                SELECT jsonb_agg(
                                    jsonb_build_object(
                                        'trollNumber', membership.trollid::text,
                                        'right', membership.policyright::text
                                    )
                                    ORDER BY membership.trollid
                                )
                                FROM app.trollpolicies AS membership
                                WHERE membership.policyid = policy.id
                                  AND membership.active = true
                            ),
                            '[]'::jsonb
                        )
                    )
                    ORDER BY policy.name, policy.id
                )
                FROM app.policies AS policy
            ),
            '[]'::jsonb
        )
    )
);
