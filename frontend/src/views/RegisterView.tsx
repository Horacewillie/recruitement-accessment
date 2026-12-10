'use client';

import Link from 'next/link';
import { useState, type FormEvent } from 'react';
import { useRouter } from 'next/navigation';
import { Alert } from '@/components/Alert';
import { Field } from '@/components/Field';
import { toApiError } from '@/api/errors';
import { useAuth } from '@/context/AuthContext';
import { hasErrors, RULES, validateRegister, type FieldErrors, type RegisterValues } from '@/lib/validation';
import { paths } from '@/routes/paths';

export function RegisterView() {
  const { register } = useAuth();
  const router = useRouter();

  const [values, setValues] = useState<RegisterValues>({ fullName: '', email: '', password: '', confirmPassword: '' });
  const [errors, setErrors] = useState<FieldErrors<RegisterValues>>({});
  const [apiError, setApiError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const set = (key: keyof RegisterValues, value: string) => setValues((v) => ({ ...v, [key]: value }));

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    const validation = validateRegister(values);
    setErrors(validation);
    if (hasErrors(validation)) return;

    setSubmitting(true);
    setApiError(null);
    try {
      await register(values.fullName, values.email, values.password);
      router.replace(paths.dashboard);
    } catch (err) {
      const apiErr = toApiError(err);
      setErrors(apiErr.fieldErrors as FieldErrors<RegisterValues>);
      setApiError(apiErr.message);
      setSubmitting(false);
    }
  };

  return (
    <>
      <h1>Create account</h1>
      {apiError && <Alert>{apiError}</Alert>}
      <form className="stack" onSubmit={handleSubmit} noValidate>
        <Field label="Full name" error={errors.fullName}>
          <input value={values.fullName} maxLength={RULES.fullNameMax} onChange={(e) => set('fullName', e.target.value)} />
        </Field>
        <Field label="Email" error={errors.email}>
          <input type="email" autoComplete="email" value={values.email} onChange={(e) => set('email', e.target.value)} />
        </Field>
        <Field label="Password" error={errors.password}>
          <input
            type="password"
            autoComplete="new-password"
            value={values.password}
            onChange={(e) => set('password', e.target.value)}
          />
        </Field>
        <span className="muted">At least {RULES.passwordMin} characters, with a letter and a digit.</span>
        <Field label="Confirm password" error={errors.confirmPassword}>
          <input
            type="password"
            autoComplete="new-password"
            value={values.confirmPassword}
            onChange={(e) => set('confirmPassword', e.target.value)}
          />
        </Field>
        <button type="submit" className="primary" disabled={submitting}>
          {submitting ? 'Creating…' : 'Register'}
        </button>
      </form>
      <p>
        Already registered? <Link href={paths.login}>Log in</Link>
      </p>
    </>
  );
}
